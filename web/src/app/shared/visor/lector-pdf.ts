import { ChangeDetectionStrategy, Component, ElementRef, TemplateRef, OnDestroy, OnInit, computed, inject, input, signal, viewChild } from '@angular/core';
import type { PDFDocumentLoadingTask, PDFDocumentProxy, RenderTask } from 'pdfjs-dist/legacy/build/pdf.mjs';
import { BotonIcono } from '../ui/boton-icono';
import { registrarControles } from './ranura-controles-visor';
import { ContextoVisor } from './contexto-visor';
import { PDFJS_CARGADOR, RUTA_PDFJS } from './pdfjs-cargador';

const FACTOR_MIN = 0.5;
const FACTOR_MAX = 4;
const PASO = 1.25;
const RELLENO = 16; // padding horizontal del área, en px
const PIXELES_MAX = 16_000_000; // tope por lienzo para no agotar memoria en móviles

interface Medida { ancho: number; alto: number }

/**
 * Lector PDF con pdf.js (Apache-2.0, servido por el propio sitio). No usa iframe/object/embed: el visor nativo de
 * los navegadores móviles no es fiable. Las páginas se pintan solo cuando están cerca de la ventana visible y los
 * lienzos lejanos se liberan. El contenido del PDF se trata como no confiable (sin XFA ni scripts).
 */
@Component({
  selector: 'app-lector-pdf',
  imports: [BotonIcono],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: flex; flex-direction: column; height: 100%; min-height: 0; }
    .pag-ind { display: inline-flex; align-items: center; gap: .25rem; padding: 0 .25rem; font-variant-numeric: tabular-nums; font-size: .9rem; white-space: nowrap; }
    .pag-ind input { width: 2.5rem; height: 1.75rem; min-height: 0; padding: 0 .25rem; text-align: center; border-width: 1px; font-size: .9rem; -moz-appearance: textfield; }
    .pag-ind input::-webkit-inner-spin-button { appearance: none; }
    .area { position: relative; flex: 1; min-height: 0; overflow: auto; background: var(--color-superficie); padding: .75rem 0; }
    .area.oculta { visibility: hidden; }
    .pag { margin: 0 auto .75rem; background: #fff; box-shadow: 0 1px 4px rgba(27, 39, 51, .35); overflow: hidden; }
    .pag canvas { display: block; }
    @media (max-width: 40rem) { .solo-ancho { display: none; } .area { padding-bottom: 4rem; } }
  `,
  template: `
    <ng-template #controles>
      @if (estado() === 'ok') {
        <app-boton-icono icono="anterior" etiqueta="Página anterior" titulo="Anterior" [deshabilitado]="paginaActual() <= 1" (pulsado)="irA(paginaActual() - 1)" />
        <span class="pag-ind">
          <input type="number" inputmode="numeric" min="1" [max]="total()" [value]="paginaActual()" (change)="irDesdeCampo($event)" aria-label="Número de página" title="Número de página" />
          / {{ total() }}
        </span>
        <app-boton-icono icono="siguiente" etiqueta="Página siguiente" titulo="Siguiente" [deshabilitado]="paginaActual() >= total()" (pulsado)="irA(paginaActual() + 1)" />
        <app-boton-icono icono="menos" etiqueta="Alejar" [deshabilitado]="factor() <= 0.5" (pulsado)="acercar(-1)" />
        <span class="visor-dato solo-ancho" aria-live="polite">{{ porcentaje() }}%</span>
        <app-boton-icono icono="mas" etiqueta="Acercar" [deshabilitado]="factor() >= 4" (pulsado)="acercar(1)" />
        <app-boton-icono icono="ajustar" etiqueta="Ajustar al ancho" titulo="Ajustar" [deshabilitado]="factor() === 1" (pulsado)="ajustarAncho()" />
      }
    </ng-template>
    @if (estado() === 'cargando') { <p class="visor-estado" role="status">Cargando documento...</p> }
    @if (estado() === 'error') {
      <div class="visor-estado" role="alert">
        <p class="alerta alerta-error">{{ error() }}</p>
        <button type="button" class="btn btn-secundario" (click)="reintentar()">Reintentar</button>
      </div>
    }
    @if (estado() === 'vacio') { <p class="visor-estado" role="status">Este PDF no tiene páginas para mostrar.</p> }
    <div #area class="area" [class.oculta]="estado() !== 'ok'" tabindex="0" role="region" [attr.aria-label]="'Documento ' + contexto().nombre" (scroll)="alDesplazar()">
      @for (n of paginas(); track n) {
        <div class="pag" [attr.data-pagina]="n" [style.width.px]="ancho(n)" [style.height.px]="alto(n)"></div>
      }
    </div>
  `,
})
export class LectorPdf implements OnInit, OnDestroy {
  readonly contexto = input.required<ContextoVisor>();

  private readonly cargarLib = inject(PDFJS_CARGADOR);
  private readonly areaRef = viewChild<ElementRef<HTMLElement>>('area');
  private readonly controles = viewChild<TemplateRef<unknown>>('controles');

  constructor() { registrarControles(() => this.controles()); }

  protected readonly estado = signal<'cargando' | 'ok' | 'error' | 'vacio'>('cargando');
  protected readonly error = signal('');
  protected readonly total = signal(0);
  protected readonly paginaActual = signal(1);
  protected readonly factor = signal(1);
  protected readonly ajuste = signal(1);
  protected readonly medidas = signal<ReadonlyMap<number, Medida>>(new Map());
  protected readonly paginas = computed(() => Array.from({ length: this.total() }, (_, i) => i + 1));
  protected readonly escala = computed(() => this.ajuste() * this.factor());
  protected readonly porcentaje = computed(() => Math.round(this.escala() * 100));

  private tarea?: PDFDocumentLoadingTask;
  private doc?: PDFDocumentProxy;
  private destruido = false;
  private marco = 0;
  private observador?: ResizeObserver;
  private anchoVisto = 0;
  private readonly renders = new Map<number, RenderTask>();
  private readonly pintadas = new Map<number, number>();
  private generacion = 0;
  private destinoSalto: number | null = null;

  ngOnInit(): void { void this.abrir(); }

  ngOnDestroy(): void {
    this.destruido = true;
    if (this.marco) cancelAnimationFrame(this.marco);
    this.observador?.disconnect();
    this.liberarTodo();
    void this.tarea?.destroy().catch(() => undefined);
    this.doc = undefined;
    this.tarea = undefined;
  }

  protected reintentar(): void {
    this.liberarTodo();
    void this.tarea?.destroy().catch(() => undefined);
    this.tarea = undefined;
    this.doc = undefined;
    this.total.set(0);
    this.medidas.set(new Map());
    void this.abrir();
  }

  protected ancho(n: number): number { const m = this.medida(n); return Math.floor(m.ancho * this.escala()); }
  protected alto(n: number): number { const m = this.medida(n); return Math.floor(m.alto * this.escala()); }

  protected acercar(dir: 1 | -1): void {
    this.cambiarFactor(dir > 0 ? this.factor() * PASO : this.factor() / PASO);
  }

  protected ajustarAncho(): void { this.cambiarFactor(1); }

  protected irDesdeCampo(ev: Event): void {
    const campo = ev.target as HTMLInputElement;
    const n = Math.round(Number(campo.value));
    if (Number.isFinite(n)) this.irA(n);
    campo.value = String(this.paginaActual());
  }

  protected irA(n: number): void {
    const destino = Math.min(Math.max(1, n), this.total());
    const area = this.areaEl();
    const pagina = this.envoltorio(destino);
    if (pagina) area.scrollTop = Math.max(0, pagina.offsetTop - area.offsetTop - 8);
    this.paginaActual.set(destino);
    this.destinoSalto = destino;
    this.revisar();
  }

  protected alDesplazar(): void {
    if (this.marco) return;
    this.marco = requestAnimationFrame(() => { this.marco = 0; this.revisar(); });
  }

  private async abrir(): Promise<void> {
    this.estado.set('cargando');
    this.error.set('');
    try {
      const lib = await this.cargarLib();
      if (this.destruido) return;
      const tarea = lib.getDocument({
        url: this.contexto().urlVer,
        cMapUrl: `${RUTA_PDFJS}cmaps/`,
        cMapPacked: true,
        standardFontDataUrl: `${RUTA_PDFJS}standard_fonts/`,
        enableXfa: false,
        withCredentials: false,
      });
      this.tarea = tarea;
      const doc = await tarea.promise;
      if (this.destruido || this.tarea !== tarea) { void tarea.destroy().catch(() => undefined); return; }
      this.doc = doc;
      if (doc.numPages === 0) { this.estado.set('vacio'); return; }
      const primera = await doc.getPage(1);
      if (this.destruido) return;
      const vp = primera.getViewport({ scale: 1 });
      primera.cleanup();
      this.medidas.set(new Map([[1, { ancho: vp.width, alto: vp.height }]]));
      this.ajuste.set(this.calcularAjuste(vp.width));
      this.factor.set(1);
      this.paginaActual.set(1);
      this.total.set(doc.numPages);
      this.estado.set('ok');
      this.vigilarAncho();
      // Espera a que Angular cree los marcos de página antes de pintar.
      requestAnimationFrame(() => this.revisar());
      setTimeout(() => this.revisar(), 0);
    } catch (e) {
      if (this.destruido) return;
      this.error.set(this.mensaje(e));
      this.estado.set('error');
    }
  }

  private mensaje(e: unknown): string {
    const nombre = (e as { name?: string } | null)?.name;
    if (nombre === 'PasswordException') return 'Este PDF está protegido con contraseña y no se puede previsualizar. Puede descargarlo.';
    if (nombre === 'InvalidPDFException') return 'El PDF no es válido o está dañado. Puede intentar descargarlo.';
    if (nombre === 'MissingPDFException') return 'El archivo ya no está disponible.';
    return 'No se pudo cargar el documento. Verifique su conexión e intente nuevamente; también puede descargarlo.';
  }

  private medida(n: number): Medida {
    const m = this.medidas();
    return m.get(n) ?? m.get(1) ?? { ancho: 612, alto: 792 };
  }

  private calcularAjuste(anchoBase: number): number {
    const disponible = this.areaEl().clientWidth - RELLENO * 2;
    return disponible > 0 && anchoBase > 0 ? disponible / anchoBase : 1;
  }

  private vigilarAncho(): void {
    if (typeof ResizeObserver === 'undefined' || this.observador) return;
    const el = this.areaEl();
    this.anchoVisto = el.clientWidth;
    this.observador = new ResizeObserver(() => {
      if (this.destruido || el.clientWidth === this.anchoVisto || el.clientWidth === 0) return;
      this.anchoVisto = el.clientWidth;
      this.ajuste.set(this.calcularAjuste(this.medida(1).ancho));
      this.reaplicar();
    });
    this.observador.observe(el);
  }

  private cambiarFactor(nuevo: number): void {
    const f = Math.min(FACTOR_MAX, Math.max(FACTOR_MIN, nuevo));
    if (f === this.factor()) return;
    this.factor.set(f);
    this.reaplicar();
  }

  /** Tras cambiar la escala: descarta lienzos viejos, conserva la página actual y vuelve a pintar lo visible. */
  private reaplicar(): void {
    const actual = this.paginaActual();
    this.liberarTodo();
    requestAnimationFrame(() => {
      if (this.destruido) return;
      const pagina = this.envoltorio(actual);
      const area = this.areaEl();
      if (pagina) area.scrollTop = Math.max(0, pagina.offsetTop - area.offsetTop - 8);
      this.revisar();
    });
  }

  private areaEl(): HTMLElement {
    const el = this.areaRef()?.nativeElement;
    if (!el) throw new Error('El área del documento no está disponible.');
    return el;
  }

  private envoltorio(n: number): HTMLElement | null {
    return this.areaEl().querySelector<HTMLElement>(`[data-pagina="${n}"]`);
  }

  /** Decide qué páginas pintar (visibles +/- una ventana), libera las lejanas y calcula la página actual. */
  private revisar(): void {
    if (this.destruido || !this.doc || this.estado() !== 'ok') return;
    const area = this.areaEl();
    const base = area.offsetTop;
    const alto = Math.max(area.clientHeight, 1);
    const arriba = area.scrollTop - alto;
    const abajo = area.scrollTop + alto * 2;
    let actual = 0;
    const marcos = area.querySelectorAll<HTMLElement>('[data-pagina]');
    marcos.forEach((m) => {
      const n = Number(m.dataset['pagina']);
      const top = m.offsetTop - base;
      const fin = top + m.offsetHeight;
      if (actual === 0 && fin > area.scrollTop + alto * 0.3) actual = n;
      if (fin >= arriba && top <= abajo) void this.pintar(n, m);
      else this.liberar(n, m);
    });
    if (actual === 0) actual = this.total();
    // Tras "Página siguiente" las últimas páginas no pueden quedar arriba del todo: se respeta el destino pedido.
    if (this.destinoSalto !== null) {
      const alFinal = area.scrollTop + area.clientHeight >= area.scrollHeight - 2;
      if (alFinal && actual >= this.destinoSalto - 1) actual = this.destinoSalto;
      else if (actual !== this.destinoSalto) this.destinoSalto = null;
    }
    if (actual !== this.paginaActual()) this.paginaActual.set(actual);
  }

  private async pintar(n: number, marco: HTMLElement): Promise<void> {
    const escala = this.escala();
    if (this.pintadas.get(n) === escala || this.renders.has(n)) return;
    const doc = this.doc;
    const gen = this.generacion;
    if (!doc) return;
    try {
      const pagina = await doc.getPage(n);
      if (this.destruido || gen !== this.generacion) { pagina.cleanup(); return; }
      const vp = pagina.getViewport({ scale: escala });
      let dpr = Math.min(window.devicePixelRatio || 1, 2);
      while (dpr > 1 && vp.width * vp.height * dpr * dpr > PIXELES_MAX) dpr -= 0.25;
      const lienzo = document.createElement('canvas');
      lienzo.width = Math.floor(vp.width * dpr);
      lienzo.height = Math.floor(vp.height * dpr);
      lienzo.style.width = `${Math.floor(vp.width)}px`;
      lienzo.style.height = `${Math.floor(vp.height)}px`;
      lienzo.setAttribute('role', 'img');
      lienzo.setAttribute('aria-label', `Página ${n} de ${this.total()}`);
      const ctx = lienzo.getContext('2d');
      if (!ctx) { pagina.cleanup(); return; }
      const render = pagina.render({ canvas: lienzo, canvasContext: ctx, viewport: vp, transform: dpr !== 1 ? [dpr, 0, 0, dpr, 0, 0] : undefined });
      this.renders.set(n, render);
      await render.promise;
      this.renders.delete(n);
      if (this.destruido || gen !== this.generacion) { lienzo.width = 0; pagina.cleanup(); return; }
      marco.replaceChildren(lienzo);
      this.pintadas.set(n, escala);
      pagina.cleanup();
      const antes = this.medidas().get(n);
      const real = pagina.getViewport({ scale: 1 });
      if (!antes || antes.ancho !== real.width || antes.alto !== real.height) {
        this.medidas.update((m) => new Map(m).set(n, { ancho: real.width, alto: real.height }));
      }
    } catch (e) {
      this.renders.delete(n);
      // Una renderización cancelada al hacer zoom o cerrar no es un error para el usuario.
      if ((e as { name?: string } | null)?.name === 'RenderingCancelledException') return;
    }
  }

  private liberar(n: number, marco: HTMLElement): void {
    this.renders.get(n)?.cancel();
    this.renders.delete(n);
    if (!this.pintadas.has(n)) return;
    this.pintadas.delete(n);
    marco.querySelectorAll('canvas').forEach((c) => { c.width = 0; c.height = 0; });
    marco.replaceChildren();
  }

  private liberarTodo(): void {
    this.generacion++;
    this.renders.forEach((r) => r.cancel());
    this.renders.clear();
    this.pintadas.clear();
    const area = this.areaRef()?.nativeElement;
    area?.querySelectorAll<HTMLElement>('[data-pagina]').forEach((m) => {
      m.querySelectorAll('canvas').forEach((c) => { c.width = 0; c.height = 0; });
      m.replaceChildren();
    });
  }
}
