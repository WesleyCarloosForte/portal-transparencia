import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { ContenidoPublico } from '../../shared/models/contenido-publico';
import { EncabezadoPagina } from '../../shared/ui/encabezado-pagina';
import { EstadoCarga } from '../../shared/ui/estado-carga';
import { IconoSitio } from '../../shared/ui/icono-sitio';
import { iconoDeContenido } from '../../shared/util/icono-contenido';
import { enlaceContenido } from '../../shared/util/enlace-contenido';
import { CargaContenidos } from './carga-contenidos';
import { ContenidosPublicosService } from './contenidos-publicos.service';

/** /servicios: guías orientativas por categoría (sacadas de los datos; el filtro vive en la URL como `categoria`). Sin trámites en línea. */
@Component({
  selector: 'app-servicios-page',
  imports: [RouterLink, EncabezadoPagina, EstadoCarga, IconoSitio],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .cuerpo { max-width: var(--ancho-publico); margin: 0 auto; padding: 1.5rem var(--espacio) 3rem; }
    .categorias { list-style: none; display: flex; flex-wrap: wrap; gap: .5rem; margin: 1.25rem 0 1.5rem; padding: 0; }
    .categorias button { font: inherit; font-weight: 600; min-height: 2.75rem; padding: 0 1rem; border-radius: 999px; border: 2px solid var(--color-primario); background: #fff; color: var(--color-primario); cursor: pointer; }
    .categorias button:hover { background: var(--color-superficie); }
    .categorias button[aria-pressed='true'] { background: var(--color-primario); color: #fff; }
    .aviso { margin: 1.25rem 0 0; }
    .servicios { list-style: none; margin: 0; padding: 0; display: grid; grid-template-columns: repeat(auto-fill, minmax(min(18rem, 100%), 1fr)); gap: 1.25rem; }
    article { height: 100%; display: flex; flex-direction: column; gap: .5rem; padding: 1.1rem 1.1rem 1rem; background: #fff; border: 1px solid var(--color-borde-suave); border-top: 5px solid var(--color-primario); border-radius: var(--radio); min-width: 0; }
    .ico { display: inline-flex; align-items: center; justify-content: center; width: 2.5rem; height: 2.5rem; border-radius: 50%; background: var(--color-superficie); color: var(--color-primario); }
    .categoria { margin: 0; font-size: var(--texto-chico); font-weight: 600; color: var(--color-texto-suave); }
    h2 { margin: 0; font-size: 1.2rem; overflow-wrap: anywhere; }
    .texto { margin: 0; overflow-wrap: anywhere; white-space: pre-line; }
    .acceso { margin-top: auto; display: inline-flex; align-items: center; gap: .4rem; min-height: 2.75rem; font-weight: 600; }
  `,
  template: `
    <app-encabezado-pagina titulo="Servicios" bajada="Guías orientativas sobre los servicios de la Municipalidad de Puerto Adela." />
    <main id="contenido" tabindex="-1" class="cuerpo">
      <app-estado-carga [cargando]="carga.cargando()" [error]="carga.error()" [vacio]="carga.items().length === 0" textoCarga="Cargando servicios..." textoVacio="Todavía no hay servicios publicados." (reintentar)="carga.cargar()">
        @if (hayPendientes()) {
          <p class="alerta alerta-aviso aviso" role="note">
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
                <span class="ico"><app-icono-sitio [nombre]="icono(s.clave, s.categoria)" /></span>
                @if (s.categoria) { <p class="categoria">{{ s.categoria }}</p> }
                <h2>{{ s.titulo }}</h2>
                @if (s.texto) { <p class="texto">{{ s.texto }}</p> }
                @if (enlace(s); as e) {
                  @if (e.interno) {
                    <a class="acceso" [routerLink]="e.destino">Ver {{ s.titulo }} <app-icono-sitio nombre="flecha" /></a>
                  } @else {
                    <a class="acceso" [href]="e.destino" target="_blank" rel="noopener noreferrer">Ver {{ s.titulo }} <app-icono-sitio nombre="externo" /><span class="solo-lectores">(se abre en otra pestaña)</span></a>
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

  protected readonly icono = iconoDeContenido;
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
