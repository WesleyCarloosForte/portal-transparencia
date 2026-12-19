import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, NgZone, afterNextRender, inject, signal, viewChild } from '@angular/core';
import { disposicionTableta, disposicionTelefono } from './bandera-disposicion';
import { BanderaTela, DisposicionBandera } from './bandera-tela';
import { esperarFotoYOcio } from './portada-foto';
import { Animable, PortadaMovimiento } from './portada-movimiento';

const FOTOGRAMA_MIN_MS = 25; // tope de ~40 fps

/**
 * Bandera de Paraguay de tela, dibujada en WebGL sobre la escena del hero: el paño lo mueve una simulación física en CPU,
 * lleva los SVG oficiales (anverso con el escudo nacional y reverso con el sello de Hacienda) y cuelga de un mástil que se
 * funde con la base. Es decorativa (canvas aria-hidden); lo único interactivo es el botón para pausarla (WCAG 2.2.2).
 * Sin WebGL o sin texturas no muestra nada y la composición queda completa.
 */
@Component({
  selector: 'app-portada-bandera',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { position: absolute; inset: 0; z-index: 1; pointer-events: none; overflow: hidden; }
    canvas { display: block; width: 100%; height: 100%; }
    canvas[hidden] { display: none; }
    .pausa { position: absolute; top: calc(var(--banda-foto, 14.5rem) + .5rem); right: .25rem; pointer-events: auto; display: inline-grid; place-items: center; width: 2.75rem; height: 2.75rem; padding: 0; color: #fff; background: none; border: 0; cursor: pointer; }
    .pausa::before { content: ''; position: absolute; width: 2rem; height: 2rem; border-radius: 50%; background: rgb(31 26 25 / .45); border: 1px solid rgb(255 255 255 / .35); }
    .pausa:hover::before { background: rgb(31 26 25 / .8); border-color: rgb(255 255 255 / .8); }
    .pausa svg { position: relative; width: .875rem; height: .875rem; fill: currentColor; }
    @media (min-width: 60rem) { .pausa { top: auto; bottom: var(--sp-3); right: calc(var(--margen-pagina) - .5rem); } }
    @media (prefers-reduced-motion: no-preference) { .pausa::before { transition: background-color 180ms ease; } }
  `,
  template: `
    <canvas #lienzo aria-hidden="true" [hidden]="!disponible()"></canvas>
    @if (mov.activo() && !mov.reducido()) {
      <button type="button" class="pausa" [attr.aria-label]="mov.pausado() ? 'Reanudar animación' : 'Pausar animación'" (click)="mov.alternar()">
        <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false">
          @if (mov.pausado()) { <path d="M8 5.5v13l11-6.5z" /> } @else { <path d="M7 5h3.5v14H7zM13.5 5H17v14h-3.5z" /> }
        </svg>
      </button>
    }
  `,
})
export class PortadaBandera {
  private readonly zona = inject(NgZone);
  private readonly anfitrion = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly lienzo = viewChild.required<ElementRef<HTMLCanvasElement>>('lienzo');
  /** Bucle, pausa y visibilidad compartidos con el follaje. */
  protected readonly mov = inject(PortadaMovimiento);

  protected readonly disponible = signal(false);

  private tela: BanderaTela | null = null;
  private quitar: (() => void) | null = null;
  private tamano = { w: 0, h: 0 };
  private destruido = false;

  private readonly animable: Animable = {
    intervaloMs: FOTOGRAMA_MIN_MS,
    listo: () => !!this.tela?.listo,
    preparar: () => this.tela?.precalentar() ?? false,
    avanzar: (dt) => this.tela?.avanzar(dt),
    dibujar: () => this.tela?.dibujar(),
    estatico: () => this.tela?.dibujar(),
  };

  constructor() {
    const destruir = inject(DestroyRef);
    afterNextRender(() => this.zona.runOutsideAngular(() => this.iniciar(destruir)));
  }

  private iniciar(destruir: DestroyRef): void {
    const canvas = this.lienzo().nativeElement;
    const perdido = (e: Event) => { e.preventDefault(); this.quitar?.(); this.quitar = null; this.tela = null; this.zona.run(() => this.disponible.set(false)); };
    const restaurado = () => { void this.crearTela(canvas); };
    canvas.addEventListener('webglcontextlost', perdido);
    canvas.addEventListener('webglcontextrestored', restaurado);
    const redim = typeof ResizeObserver === 'function' ? new ResizeObserver(() => { this.medir(); this.mov.redibujar(this.animable); }) : null;
    redim?.observe(this.anfitrion.nativeElement);

    void this.crearTela(canvas);

    destruir.onDestroy(() => {
      this.destruido = true;
      this.quitar?.();
      canvas.removeEventListener('webglcontextlost', perdido);
      canvas.removeEventListener('webglcontextrestored', restaurado);
      redim?.disconnect();
      this.tela?.destruir();
      this.tela = null;
    });
  }

  private async crearTela(canvas: HTMLCanvasElement): Promise<void> {
    await esperarFotoYOcio(this.anfitrion.nativeElement);
    if (this.destruido) return;
    const caja = this.anfitrion.nativeElement.getBoundingClientRect();
    const movil = caja.width < 640;
    const dpr = window.devicePixelRatio || 1;
    const tela = BanderaTela.crear(canvas, {
      movil,
      anchoTextura: movil && dpr < 2 ? 1024 : 2048,
      urlAnverso: '/imagenes/bandera-paraguay-anverso-4c070143.svg',
      urlReverso: '/imagenes/bandera-paraguay-reverso-b5127f96.svg',
    });
    if (!tela) return;
    if (!(await tela.cargarTexturas()) || this.destruido) { tela.destruir(); return; }
    this.tela = tela;
    this.tamano = { w: 0, h: 0 };
    this.medir();
    this.zona.run(() => this.disponible.set(true));
    this.quitar = this.mov.registrar(this.animable, this.anfitrion.nativeElement);
  }

  /** Ajusta el lienzo al tamaño del hero con un DPR acotado (1.5 en móvil, 1.75 en escritorio). */
  private medir(): void {
    const tela = this.tela;
    if (!tela) return;
    const caja = this.anfitrion.nativeElement.getBoundingClientRect();
    if (caja.width < 1 || caja.height < 1) return;
    const dpr = Math.min(window.devicePixelRatio || 1, caja.width < 640 ? 1.5 : 1.75);
    const w = Math.round(caja.width * dpr);
    const h = Math.round(caja.height * dpr);
    const canvas = this.lienzo().nativeElement;
    if (w !== this.tamano.w || h !== this.tamano.h) {
      canvas.width = w;
      canvas.height = h;
      this.tamano = { w, h };
    }
    tela.ajustar(w, h, dpr, this.disposicion(caja));
  }

  /**
   * Composición en píxeles CSS. Escritorio: mástil a la derecha del texto y del buscador (al menos 2.5rem), bandera entera.
   * Tablet y teléfono: bandera en la zona de la foto, por encima del título. El paño completo ocupa
   * ~0.71 de su ancho en alto y ~1.02 en horizontal.
   */
  private disposicion(caja: DOMRect): DisposicionBandera {
    const W = caja.width, H = caja.height;
    const escena = this.anfitrion.nativeElement.parentElement;
    const rel = (sel: string): DOMRect | null => escena?.querySelector(sel)?.getBoundingClientRect() ?? null;
    if (W >= 960) {
      const derechaTexto = Math.max(...['form', '.frase', '.lema'].map((s) => (rel(s)?.right ?? caja.left) - caja.left));
      const x0 = derechaTexto + 44;
      const libre = Math.max(0, W - 48 - x0);
      const fraccion = W >= 1280 ? 0.3 : 0.28;
      const panoAncho = Math.max(120, Math.min(W * fraccion, libre / 1.02, (H - 100) / 0.71));
      const mastilX = Math.max(x0, x0 + (libre - 1.02 * panoAncho) / 2);
      return { mastilX, panoSuperior: 56 + 0.07 * panoAncho, panoAncho, mastilAncho: panoAncho < 300 ? 6 : 8, fundidoIni: H * 0.72, fundidoFin: H };
    }
    const banda = (rel('h1')?.top ?? caja.top + 232) - caja.top;
    const d = W < 640 ? disposicionTelefono(W, banda) : disposicionTableta(W, banda);
    return d;
  }
}
