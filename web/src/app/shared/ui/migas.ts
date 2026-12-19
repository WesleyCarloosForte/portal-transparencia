import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Miga } from '../models/miga';

/** Ruta de navegación (Inicio > ... > página actual). El último tramo, sin enlace, es la página actual. */
@Component({
  selector: 'app-migas',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    ol { list-style: none; display: flex; flex-wrap: wrap; gap: .25rem .5rem; margin: 0 0 .75rem; padding: 0; font-size: var(--texto-chico); }
    li + li::before { content: '/'; margin-right: .5rem; color: var(--color-texto-suave); }
    li[aria-current] { color: var(--color-texto-suave); overflow-wrap: anywhere; }
  `,
  template: `
    <nav aria-label="Ubicación">
      <ol>
        @for (m of items(); track $index) {
          @if (m.ruta) { <li><a [routerLink]="m.ruta">{{ m.texto }}</a></li> }
          @else { <li aria-current="page">{{ m.texto }}</li> }
        }
      </ol>
    </nav>
  `,
})
export class Migas {
  readonly items = input.required<Miga[]>();
}
