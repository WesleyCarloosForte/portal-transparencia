import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { EncabezadoPagina } from '../../shared/ui/encabezado-pagina';
import { EstadoCarga } from '../../shared/ui/estado-carga';
import { IconoSitio } from '../../shared/ui/icono-sitio';
import { iconoDeContenido } from '../../shared/util/icono-contenido';
import { TEXTO_PENDIENTE } from '../../shared/util/texto-pendiente';
import { CargaContenidos } from './carga-contenidos';
import { ContenidosPublicosService } from './contenidos-publicos.service';

/** /autoridades: Intendencia y Junta. Sin nombres ni fotos hasta que el municipio los confirme. */
@Component({
  selector: 'app-autoridades-page',
  imports: [EncabezadoPagina, EstadoCarga, IconoSitio],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .cuerpo { max-width: var(--ancho-publico); margin: 0 auto; padding: 1.5rem var(--espacio) 3rem; }
    ul { list-style: none; margin: 0; padding: 0; display: grid; grid-template-columns: repeat(auto-fit, minmax(min(20rem, 100%), 1fr)); gap: 1.25rem; }
    article { height: 100%; padding: 1.25rem; background: #fff; border: 1px solid var(--color-borde-suave); border-left: 6px solid var(--color-primario); border-radius: var(--radio); min-width: 0; }
    .ico { display: inline-flex; align-items: center; justify-content: center; width: 2.5rem; height: 2.5rem; margin-bottom: .6rem; border-radius: 50%; background: var(--color-superficie); color: var(--color-primario); }
    h2 { margin: 0 0 .5rem; font-size: 1.3rem; color: var(--color-profundo); overflow-wrap: anywhere; }
    p { margin: 0 0 .75rem; overflow-wrap: anywhere; white-space: pre-line; }
    dl { margin: 0; padding-top: .75rem; border-top: 1px solid var(--color-borde-suave); }
    dt { font-size: var(--texto-chico); font-weight: 600; color: var(--color-texto-suave); }
    dd { margin: .15rem 0 0; font-weight: 600; }
  `,
  template: `
    <app-encabezado-pagina titulo="Autoridades" bajada="Los órganos de gobierno de la Municipalidad de Puerto Adela." />
    <main id="contenido" tabindex="-1" class="cuerpo">
      <app-estado-carga [cargando]="carga.cargando()" [error]="carga.error()" [vacio]="carga.items().length === 0" textoCarga="Cargando autoridades..." textoVacio="Todavía no hay información de autoridades publicada." (reintentar)="carga.cargar()">
        <ul>
          @for (a of carga.items(); track a.clave) {
            <li>
              <article>
                <span class="ico"><app-icono-sitio [nombre]="icono(a.clave, a.categoria)" /></span>
                <h2>{{ a.titulo }}</h2>
                @if (a.texto) { <p>{{ a.texto }}</p> }
                @if (a.pendienteConfirmacion) {
                  <dl><dt>Nombres</dt><dd>{{ pendiente }}</dd></dl>
                }
              </article>
            </li>
          }
        </ul>
      </app-estado-carga>
    </main>
  `,
})
export class AutoridadesPage {
  protected readonly pendiente = TEXTO_PENDIENTE;
  protected readonly carga = new CargaContenidos(inject(ContenidosPublicosService), 'autoridad', 'No se pudieron cargar las autoridades. Intente nuevamente.');

  protected readonly icono = iconoDeContenido;

  constructor() {
    this.carga.cargar();
  }
}
