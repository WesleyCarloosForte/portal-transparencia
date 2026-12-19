import { ChangeDetectionStrategy, Component, computed, effect, ElementRef, inject, input, signal, viewChild } from '@angular/core';
import { PublicoService } from '../../features/publico/publico.service';
import { ArchivoPublico } from '../models/archivo-publico';

/**
 * Fotos de una publicación en carrusel: una foto completa por vez (sin recorte), flechas, contador y miniaturas.
 * Móvil: deslizar (scroll-snap nativo). Escritorio: flechas del teclado con el foco en el carrusel. Sin avance automático.
 * Solo <img> (un SVG nunca se inserta en el HTML). Carga: la primera de inmediato; cada siguiente recién cuando la
 * anterior ya cargó y se llega a ella. Las miniaturas reutilizan la URL de la foto ya cargada (caché), nunca la piden antes.
 */
@Component({
  selector: 'app-galeria-imagenes',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; margin: 0 calc(var(--margen-pagina) * -1) var(--sp-5); }
    .carrusel { display: grid; gap: var(--sp-2); }
    .marco { position: relative; background: var(--color-superficie); overflow: hidden; aspect-ratio: 4 / 3; max-height: 36rem; width: 100%; }
    .pista { display: flex; height: 100%; overflow-x: auto; overscroll-behavior-x: contain; scroll-snap-type: x mandatory; scrollbar-width: none; }
    .pista::-webkit-scrollbar { display: none; }
    .una .pista { overflow: hidden; }
    .diapositiva { flex: 0 0 100%; min-width: 0; height: 100%; scroll-snap-align: center; scroll-snap-stop: always; display: grid; place-items: center; }
    .diapositiva img { display: block; width: 100%; height: 100%; object-fit: contain; }
    .espera, .fallo { margin: 0; padding: var(--sp-4); color: var(--color-texto-suave); text-align: center; }
    .flecha { position: absolute; top: 50%; transform: translateY(-50%); inline-size: var(--alto-toque); block-size: var(--alto-toque); display: grid; place-items: center; padding: 0; border: 1px solid var(--color-borde); border-radius: 50%; background: rgba(255, 255, 255, .92); color: var(--color-profundo); cursor: pointer; }
    .flecha:hover { background: #fff; border-color: var(--color-primario); }
    .flecha[aria-disabled='true'] { opacity: .4; cursor: default; }
    .flecha.ant { left: var(--sp-2); }
    .flecha.sig { right: var(--sp-2); }
    .flecha svg { inline-size: 1.25rem; block-size: 1.25rem; }
    .pie { display: flex; align-items: center; padding: 0 var(--margen-pagina); }
    .contador { margin: 0; color: var(--color-texto-suave); font-size: var(--fs-chico); font-variant-numeric: tabular-nums; }
    .miniaturas { display: flex; gap: var(--sp-2); list-style: none; margin: 0; padding: var(--sp-1) var(--margen-pagina); overflow-x: auto; scrollbar-width: thin; }
    .miniaturas li { flex: 0 0 auto; }
    .mini { position: relative; display: grid; place-items: center; inline-size: 4rem; block-size: 3rem; padding: 0; overflow: hidden; border: 1px solid var(--color-borde-suave); border-radius: 4px; background: var(--color-superficie); color: var(--color-texto-suave); font: inherit; font-size: var(--fs-chico); cursor: pointer; }
    .mini::after { content: ''; position: absolute; inset: auto 0 0 0; height: 3px; background: transparent; }
    .mini[aria-current='true'] { border-color: var(--color-primario); }
    .mini[aria-current='true']::after { background: var(--color-primario); }
    .mini img { display: block; inline-size: 100%; block-size: 100%; object-fit: cover; }
    @media (min-width: 45rem) {
      :host { margin-left: 0; margin-right: 0; }
      .marco { aspect-ratio: 16 / 10; border-radius: var(--radio); }
      .pie, .miniaturas { padding-left: 0; padding-right: 0; }
    }
  `,
  template: `
    <section class="carrusel" [class.una]="total() === 1" role="region" aria-roledescription="carrusel" [attr.aria-label]="'Fotos de ' + titulo()">
      <div class="marco">
        <div class="pista" #pista [attr.tabindex]="total() > 1 ? 0 : null" [attr.aria-label]="total() > 1 ? 'Fotos, use las flechas izquierda y derecha para cambiar' : null"
          (scroll)="alDesplazar()" (keydown)="alTeclear($event)">
          @for (a of imagenes(); track a.archivoId; let i = $index) {
            <div class="diapositiva" role="group" aria-roledescription="diapositiva" [attr.aria-label]="(i + 1) + ' de ' + total()">
              @if (fallidas().has(a.archivoId)) {
                <p class="fallo" role="status">No se pudo cargar la imagen{{ total() > 1 ? ' ' + (i + 1) + ' de ' + total() : '' }}.</p>
              } @else if (i <= alcance()) {
                <img [src]="url(a)" [alt]="alt(i)" [attr.loading]="i === 0 ? 'eager' : 'lazy'" [attr.fetchpriority]="i === 0 ? 'high' : null" decoding="async"
                  (load)="alCargar(a.archivoId, i)" (error)="marcar(fallidas, a.archivoId)" />
              } @else {
                <p class="espera" aria-hidden="true">{{ i + 1 }} de {{ total() }}</p>
              }
            </div>
          }
        </div>
        @if (total() > 1) {
          <button type="button" class="flecha ant" aria-label="Imagen anterior" [attr.aria-disabled]="actual() === 0" (click)="ir(actual() - 1)">
            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M15 5l-7 7 7 7" /></svg>
          </button>
          <button type="button" class="flecha sig" aria-label="Imagen siguiente" [attr.aria-disabled]="actual() === total() - 1" (click)="ir(actual() + 1)">
            <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M9 5l7 7-7 7" /></svg>
          </button>
        }
      </div>
      @if (total() > 1) {
        <div class="pie"><p class="contador" aria-live="polite" aria-atomic="true">Foto {{ actual() + 1 }} de {{ total() }}</p></div>
        <ul class="miniaturas" #tira aria-label="Miniaturas">
          @for (a of imagenes(); track a.archivoId; let i = $index) {
            <li>
              <button type="button" class="mini" [attr.aria-label]="'Ir a la imagen ' + (i + 1) + ' de ' + total()" [attr.aria-current]="i === actual() ? 'true' : null" (click)="ir(i)">
                @if (cargadas().has(a.archivoId) && !fallidas().has(a.archivoId)) {
                  <img [src]="url(a)" alt="" decoding="async" />
                } @else {
                  {{ i + 1 }}
                }
              </button>
            </li>
          }
        </ul>
      }
    </section>
  `,
})
export class GaleriaImagenes {
  private readonly servicio = inject(PublicoService);
  private readonly pista = viewChild<ElementRef<HTMLElement>>('pista');
  private readonly tira = viewChild<ElementRef<HTMLElement>>('tira');

  readonly publicacionId = input.required<string>();
  readonly titulo = input.required<string>();
  readonly imagenes = input.required<readonly ArchivoPublico[]>();

  protected readonly actual = signal(0);
  /** Índice más alto cuya imagen ya puede pedirse al servidor. */
  protected readonly alcance = signal(0);
  protected readonly cargadas = signal<ReadonlySet<string>>(new Set());
  protected readonly fallidas = signal<ReadonlySet<string>>(new Set());
  protected readonly total = computed(() => this.imagenes().length);

  constructor() {
    // Mantiene visible la miniatura actual dentro de la tira, sin mover la página.
    effect(() => {
      const i = this.actual();
      const tira = this.tira()?.nativeElement;
      const mini = tira?.children[i] as HTMLElement | undefined;
      if (!tira || !mini) return;
      const izq = mini.offsetLeft - tira.offsetLeft;
      if (izq < tira.scrollLeft || izq + mini.offsetWidth > tira.scrollLeft + tira.clientWidth) {
        tira.scrollLeft = izq - (tira.clientWidth - mini.offsetWidth) / 2;
      }
    });
  }

  protected url(a: ArchivoPublico): string {
    return this.servicio.urlVer(this.publicacionId(), a.archivoId);
  }

  protected alt(i: number): string {
    return this.total() > 1 ? `${this.titulo()}, imagen ${i + 1} de ${this.total()}` : `${this.titulo()}, imagen`;
  }

  protected ir(destino: number): void {
    if (destino < 0 || destino >= this.total()) return;
    this.fijar(destino);
    const pista = this.pista()?.nativeElement;
    if (!pista) return;
    const reducido = typeof matchMedia === 'function' && matchMedia('(prefers-reduced-motion: reduce)').matches;
    pista.scrollTo?.({ left: destino * pista.clientWidth, behavior: reducido ? 'auto' : 'smooth' });
  }

  protected alDesplazar(): void {
    const pista = this.pista()?.nativeElement;
    if (!pista || pista.clientWidth === 0) return;
    this.fijar(Math.min(this.total() - 1, Math.max(0, Math.round(pista.scrollLeft / pista.clientWidth))));
  }

  protected alTeclear(e: KeyboardEvent): void {
    if (e.key === 'ArrowLeft' || e.key === 'ArrowRight') {
      e.preventDefault();
      this.ir(this.actual() + (e.key === 'ArrowRight' ? 1 : -1));
    }
  }

  protected alCargar(id: string, i: number): void {
    this.marcar(this.cargadas, id);
    if (i === this.actual()) this.alcance.update((a) => Math.max(a, i + 1));
  }

  protected marcar(conjunto: ReturnType<typeof signal<ReadonlySet<string>>>, id: string): void {
    conjunto.update((s) => new Set(s).add(id));
    if (conjunto === this.fallidas) this.alcance.update((a) => Math.max(a, this.actual() + 1));
  }

  private fijar(i: number): void {
    this.actual.set(i);
    this.alcance.update((a) => Math.max(a, i));
    // Si la foto ya estaba cargada, la siguiente puede pedirse enseguida.
    const a = this.imagenes()[i];
    if (a && this.cargadas().has(a.archivoId)) this.alcance.update((x) => Math.max(x, i + 1));
  }
}
