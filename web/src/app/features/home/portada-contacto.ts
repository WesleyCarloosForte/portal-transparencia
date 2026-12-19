import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { IconoSitio } from '../../shared/ui/icono-sitio';

/** Cierre de la portada: lleva a /contacto, donde están los datos publicados (o su estado pendiente). Sin datos propios. */
@Component({
  selector: 'app-portada-contacto',
  imports: [RouterLink, IconoSitio],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; }
    .interior { max-width: var(--ancho-publico); margin: 0 auto; padding: 3.5rem var(--espacio); }
    .tarjeta { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: 1rem 2rem; padding: 1.5rem 1.75rem; background: #fff; border: 1px solid var(--color-borde-suave); border-left: 6px solid var(--color-primario); border-radius: var(--radio); }
    h2 { margin: 0 0 .25rem; }
    p { margin: 0; max-width: 40rem; }
    @media (max-width: 40rem) { .interior { padding: 2.5rem var(--espacio); } .tarjeta { padding: 1.25rem; } }
  `,
  template: `
    <div class="interior">
      <section class="tarjeta" aria-labelledby="t-contacto-portada">
        <div>
          <h2 id="t-contacto-portada">Contacto</h2>
          <p>Dirección, correo, teléfono y horario de atención de la Municipalidad de Puerto Adela.</p>
        </div>
        <a class="btn" routerLink="/contacto">Ver datos de contacto <app-icono-sitio nombre="flecha" /></a>
      </section>
    </div>
  `,
})
export class PortadaContacto {}
