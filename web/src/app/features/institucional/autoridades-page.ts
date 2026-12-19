import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { EstadoCarga } from '../../shared/ui/estado-carga';
import { TEXTO_PENDIENTE } from '../../shared/util/texto-pendiente';
import { CargaContenidos } from './carga-contenidos';
import { ContenidosPublicosService } from './contenidos-publicos.service';

/** /autoridades: Intendencia y Junta. Sin nombres ni fotos hasta que el municipio los confirme. */
@Component({
  selector: 'app-autoridades-page',
  imports: [EstadoCarga],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .bajada { margin: calc(var(--sp-3) * -1) 0 var(--sp-5); max-width: 42rem; color: var(--color-texto-suave); }
    ul { list-style: none; margin: 0; padding: 0; }
    li { border-top: 1px solid var(--color-borde-suave); }
    article { padding: var(--sp-5) 0; min-width: 0; display: grid; gap: var(--sp-2); }
    h2 { margin: 0; font-size: 1.125rem; overflow-wrap: anywhere; }
    p { margin: 0; max-width: 42rem; overflow-wrap: anywhere; white-space: pre-line; }
    dl { margin: 0; font-size: var(--fs-chico); color: var(--color-texto-suave); }
    dt { display: inline; font-weight: 600; }
    dt::after { content: ':'; }
    dd { display: inline; margin: 0 0 0 var(--sp-1); }
    @media (min-width: 45rem) {
      article { grid-template-columns: minmax(0, 1fr) minmax(0, 2fr); column-gap: var(--sp-7); align-items: start; }
      article > * { grid-column: 2; }
      article > h2 { grid-column: 1; grid-row: 1 / span 3; }
    }
  `,
  template: `
    <main id="contenido" tabindex="-1" class="contenedor">
      <h1>Autoridades</h1>
      <p class="bajada">Los órganos de gobierno de la Municipalidad de Puerto Adela.</p>
      <app-estado-carga [cargando]="carga.cargando()" [error]="carga.error()" [vacio]="carga.items().length === 0" textoCarga="Cargando autoridades..." textoVacio="Todavía no hay información de autoridades publicada." (reintentar)="carga.cargar()">
        <ul>
          @for (a of carga.items(); track a.clave) {
            <li>
              <article>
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

  constructor() {
    this.carga.cargar();
  }
}
