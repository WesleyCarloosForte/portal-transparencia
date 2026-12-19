import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ContenidoPublico } from '../../shared/models/contenido-publico';
import { EstadoCarga } from '../../shared/ui/estado-carga';
import { enlaceContenido } from '../../shared/util/enlace-contenido';
import { CargaContenidos } from './carga-contenidos';
import { ContenidosPublicosService } from './contenidos-publicos.service';

/** /servicios: guías orientativas por categoría (sacadas de los datos; el filtro vive en la URL como `categoria`). Sin trámites en línea. */
@Component({
  selector: 'app-servicios-page',
  imports: [RouterLink, EstadoCarga],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .bajada { margin: calc(var(--sp-3) * -1) 0 var(--sp-5); max-width: 42rem; color: var(--color-texto-suave); }
    .aviso { margin: 0 0 var(--sp-5); max-width: 42rem; color: var(--color-texto-suave); font-size: var(--fs-chico); }
    .categorias { list-style: none; display: flex; flex-wrap: wrap; gap: 0 var(--sp-5); margin: 0 0 var(--sp-4); padding: 0; }
    .categorias button { font: inherit; font-weight: 600; min-height: var(--alto-toque); padding: 0; border: 0; border-bottom: 3px solid transparent; background: none; color: var(--color-texto-suave); cursor: pointer; }
    .categorias button:hover { color: var(--color-profundo); }
    .categorias button[aria-pressed='true'] { color: var(--color-profundo); border-bottom-color: var(--color-primario); }
    .servicios { list-style: none; margin: 0; padding: 0; }
    .servicios > li { border-top: 1px solid var(--color-borde-suave); }
    article { padding: var(--sp-5) 0; min-width: 0; display: grid; gap: var(--sp-2); }
    h2 { margin: 0; font-size: 1.125rem; overflow-wrap: anywhere; }
    .categoria { margin: 0; font-size: var(--fs-chico); color: var(--color-texto-suave); }
    .texto { margin: 0; max-width: 42rem; overflow-wrap: anywhere; white-space: pre-line; }
    .acceso { display: inline-flex; align-items: center; min-height: var(--alto-toque); font-weight: 600; justify-self: start; }
    @media (min-width: 45rem) {
      article { grid-template-columns: minmax(0, 1fr) minmax(0, 2fr); column-gap: var(--sp-7); align-items: start; }
      article > * { grid-column: 2; }
      article > h2 { grid-column: 1; grid-row: 1 / span 3; }
    }
  `,
  template: `
    <main id="contenido" tabindex="-1" class="contenedor">
      <h1>Servicios</h1>
      <p class="bajada">Guías orientativas sobre los servicios de la Municipalidad de Puerto Adela.</p>
      <app-estado-carga [cargando]="carga.cargando()" [error]="carga.error()" [vacio]="carga.items().length === 0" textoCarga="Cargando servicios..." textoVacio="Todavía no hay servicios publicados." (reintentar)="carga.cargar()">
        @if (hayPendientes()) {
          <p class="aviso" role="note">
            Los requisitos, costos y plazos están sujetos a confirmación municipal. Esta información es orientativa y desde este sitio no se pueden realizar trámites en línea.
          </p>
        }
        @if (categorias().length > 1) {
          <ul class="categorias" aria-label="Filtrar por categoría">
            <li><button type="button" [attr.aria-pressed]="!categoriaActiva()" (click)="elegir(null)">Todas</button></li>
            @for (c of categorias(); track c) {
              <li><button type="button" [attr.aria-pressed]="categoriaActiva() === c" (click)="elegir(c)">{{ c }}</button></li>
            }
          </ul>
        }
        <p role="status" class="solo-lectores">{{ visibles().length }} servicios mostrados</p>
        <ul class="servicios">
          @for (s of visibles(); track s.clave) {
            <li>
              <article>
                <h2>{{ s.titulo }}</h2>
                @if (s.texto) { <p class="texto">{{ s.texto }}</p> }
                @if (s.categoria) { <p class="categoria">{{ s.categoria }}</p> }
                @if (enlace(s); as e) {
                  @if (e.interno) {
                    <a class="acceso" [routerLink]="e.destino">Ver {{ s.titulo }}</a>
                  } @else {
                    <a class="acceso" [href]="e.destino" target="_blank" rel="noopener noreferrer">Ver {{ s.titulo }}<span class="solo-lectores"> (se abre en otra pestaña)</span></a>
                  }
                }
              </article>
            </li>
          }
        </ul>
      </app-estado-carga>
    </main>
  `,
})
export class ServiciosPage {
  private readonly router = inject(Router);
  protected readonly carga = new CargaContenidos(inject(ContenidosPublicosService), 'servicio', 'No se pudieron cargar los servicios. Intente nuevamente.');

  readonly categoria = input<string | undefined>();

  protected readonly categorias = computed(() => {
    const c = new Set<string>();
    for (const s of this.carga.items()) if (s.categoria?.trim()) c.add(s.categoria.trim());
    return [...c].sort((a, b) => a.localeCompare(b, 'es'));
  });
  /** Solo vale una categoría que exista en los datos; si no, se muestran todas. */
  protected readonly categoriaActiva = computed(() => {
    const v = this.categoria()?.trim();
    return v && this.categorias().includes(v) ? v : null;
  });
  protected readonly visibles = computed(() => {
    const c = this.categoriaActiva();
    return c ? this.carga.items().filter((s) => s.categoria?.trim() === c) : this.carga.items();
  });
  protected readonly hayPendientes = computed(() => this.carga.items().some((s) => s.pendienteConfirmacion));

  constructor() {
    this.carga.cargar();
  }

  protected elegir(c: string | null): void {
    void this.router.navigate([], { queryParams: { categoria: c }, queryParamsHandling: 'merge' });
  }

  protected enlace(s: ContenidoPublico) {
    return enlaceContenido(s.enlace);
  }
}
