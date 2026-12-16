import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { EncabezadoPagina } from '../../shared/ui/encabezado-pagina';
import { EstadoCarga } from '../../shared/ui/estado-carga';
import { CargaContenidos } from './carga-contenidos';
import { ContenidosPublicosService } from './contenidos-publicos.service';

/** /ciudad: textos de la base y fotos de la ciudad optimizadas (sin personas ni carteles). */
@Component({
  selector: 'app-ciudad-page',
  imports: [EncabezadoPagina, EstadoCarga],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .cuerpo { max-width: var(--ancho-publico); margin: 0 auto; padding: 1.5rem var(--espacio) 3rem; display: grid; gap: 2rem; }
    .fotos { display: grid; grid-template-columns: repeat(auto-fit, minmax(min(22rem, 100%), 1fr)); gap: 1rem; margin: 0; }
    figure { margin: 0; min-width: 0; }
    figure img { display: block; width: 100%; height: auto; aspect-ratio: 16 / 9; object-fit: cover; border-radius: var(--radio); background: var(--color-superficie); }
    .datos { display: grid; gap: 1.25rem; max-width: 46rem; }
    h2 { margin: 0 0 .35rem; font-size: 1.3rem; color: var(--color-profundo); }
    p { margin: 0; overflow-wrap: anywhere; white-space: pre-line; }
  `,
  template: `
    <app-encabezado-pagina titulo="La ciudad" bajada="Puerto Adela, departamento de Canindeyú." />
    <main id="contenido" tabindex="-1" class="cuerpo">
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
