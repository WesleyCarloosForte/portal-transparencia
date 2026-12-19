import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { EstadoCarga } from '../../shared/ui/estado-carga';
import { CargaContenidos } from './carga-contenidos';
import { ContenidosPublicosService } from './contenidos-publicos.service';

/** /ciudad: textos de la base y fotos de la ciudad optimizadas (sin personas ni carteles). */
@Component({
  selector: 'app-ciudad-page',
  imports: [EstadoCarga],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .bajada { margin: calc(var(--sp-3) * -1) 0 var(--sp-5); max-width: 42rem; color: var(--color-texto-suave); }
    .fotos { display: grid; grid-template-columns: minmax(0, 1fr); gap: var(--sp-3); margin: 0 0 var(--sp-6); }
    figure { margin: 0; min-width: 0; }
    figure img { display: block; width: 100%; height: auto; aspect-ratio: 16 / 9; object-fit: cover; background: var(--color-superficie); }
    .datos > section { padding: var(--sp-5) 0; border-top: 1px solid var(--color-borde-suave); display: grid; gap: var(--sp-2); }
    h2 { margin: 0; font-size: 1.125rem; }
    p { margin: 0; max-width: 42rem; overflow-wrap: anywhere; white-space: pre-line; }
    @media (min-width: 45rem) {
      .fotos { grid-template-columns: repeat(2, minmax(0, 1fr)); gap: var(--sp-4); }
      .datos > section { grid-template-columns: minmax(0, 1fr) minmax(0, 2fr); column-gap: var(--sp-7); align-items: start; }
    }
  `,
  template: `
    <main id="contenido" tabindex="-1" class="contenedor">
      <h1>La ciudad</h1>
      <p class="bajada">Puerto Adela, departamento de Canindeyú.</p>
      <div class="fotos">
        <figure>
          <img src="/imagenes/portada-1280.webp" srcset="/imagenes/portada-movil-720.webp 720w, /imagenes/portada-1280.webp 1280w" sizes="(max-width: 48rem) 100vw, 50vw" width="1280" height="575" alt="Avenida con árboles en el centro y vegetación a los costados, en Puerto Adela" loading="eager" decoding="async" />
        </figure>
        <figure>
          <img src="/imagenes/ciudad-calle-1280.webp" srcset="/imagenes/ciudad-calle-720.webp 720w, /imagenes/ciudad-calle-1280.webp 1280w" sizes="(max-width: 48rem) 100vw, 50vw" width="1280" height="575" alt="Calle asfaltada con senda peatonal y canteros con flores, en Puerto Adela" loading="eager" decoding="async" />
        </figure>
      </div>
      <app-estado-carga [cargando]="carga.cargando()" [error]="carga.error()" [vacio]="carga.items().length === 0" textoCarga="Cargando datos de la ciudad..." textoVacio="Todavía no hay datos de la ciudad publicados." (reintentar)="carga.cargar()">
        <div class="datos">
          @for (c of carga.items(); track c.clave) {
            <section>
              <h2>{{ c.titulo }}</h2>
              @if (c.texto) { <p>{{ c.texto }}</p> }
            </section>
          }
        </div>
      </app-estado-carga>
    </main>
  `,
})
export class CiudadPage {
  protected readonly carga = new CargaContenidos(inject(ContenidosPublicosService), 'ciudad', 'No se pudieron cargar los datos de la ciudad. Intente nuevamente.');

  constructor() {
    this.carga.cargar();
  }
}
