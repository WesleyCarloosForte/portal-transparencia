import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { IconoSitio } from '../../shared/ui/icono-sitio';

/** Franja de la ciudad. Solo datos confirmados: departamento de Canindeyú y Ley N° 6098. */
@Component({
  selector: 'app-portada-ciudad',
  imports: [RouterLink, IconoSitio],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; background: var(--color-superficie); border-top: 1px solid var(--color-borde-suave); }
    .interior { max-width: var(--ancho-publico); margin: 0 auto; padding: 2rem var(--espacio); display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: 1rem 2rem; }
    h2 { margin: 0 0 .25rem; }
    p { margin: 0; max-width: 40rem; }
  `,
  template: `
    <section class="interior" aria-labelledby="t-ciudad">
      <div>
        <h2 id="t-ciudad">La ciudad</h2>
        <p>Puerto Adela, departamento de Canindeyú. Ley N° 6098.</p>
      </div>
      <a class="btn btn-secundario" routerLink="/ciudad">Conocer Puerto Adela <app-icono-sitio nombre="flecha" /></a>
    </section>
  `,
})
export class PortadaCiudad {}
