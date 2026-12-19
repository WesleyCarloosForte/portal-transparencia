import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { NodoModulo } from '../models/nodo-modulo';
import { tieneDocumentos } from '../util/arbol-modulos';
import { rutaSeccion } from '../util/ruta-seccion';

/**
 * Navegación entre categorías: en un grupo, enlaces a sus categorías; en una categoría, a sus hermanas del mismo grupo
 * con la actual marcada (aria-current). Solo muestra las que tienen documentos (y siempre la actual).
 */
@Component({
  selector: 'app-categorias-relacionadas',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; }
    section { margin: 0 0 1.25rem; }
    h2 { font-size: 1.05rem; margin: 0 0 .5rem; }
    ul { list-style: none; margin: 0; padding: 0; display: grid; grid-template-columns: repeat(auto-fill, minmax(min(14rem, 100%), 1fr)); gap: .5rem; }
    a { display: block; height: 100%; padding: .55rem .8rem; background: #fff; border: 1px solid var(--color-borde-suave); border-radius: var(--radio); color: var(--color-profundo); font-weight: 600; text-decoration: none; overflow-wrap: anywhere; }
    a:hover { background: var(--color-superficie); border-color: var(--color-primario); }
    a[aria-current='page'] { background: var(--color-primario); border-color: var(--color-primario); color: var(--color-sobre-primario); }
    .cuenta { display: block; font-weight: 400; font-size: var(--texto-chico); }
  `,
  template: `
    @if (hijas().length > 0) {
      <section aria-labelledby="cat-hijas">
        <h2 id="cat-hijas">Categorías de {{ nodo()?.nombre }}</h2>
        <ul>
          @for (c of hijas(); track c.id) {
            <li><a [routerLink]="ruta(c.slug)">{{ c.nombre }} @if (c.totalPublicaciones !== undefined) { <span class="cuenta">{{ c.totalPublicaciones }} {{ c.totalPublicaciones === 1 ? 'documento' : 'documentos' }}</span> }</a></li>
          }
        </ul>
      </section>
    }
    @if (hermanas().length > 1) {
      <section aria-labelledby="cat-hermanas">
        <h2 id="cat-hermanas">Más en {{ nodo()?.padre?.nombre }}</h2>
        <ul>
          @for (c of hermanas(); track c.id) {
            <li><a [routerLink]="ruta(c.slug)" [attr.aria-current]="c.id === nodo()?.id ? 'page' : null">{{ c.nombre }}</a></li>
          }
        </ul>
      </section>
    }
  `,
})
export class CategoriasRelacionadas {
  readonly nodo = input<NodoModulo | null>(null);

  protected readonly hijas = computed(() => (this.nodo()?.hijos ?? []).filter(tieneDocumentos));
  protected readonly hermanas = computed(() => {
    const n = this.nodo();
    return (n?.padre?.hijos ?? []).filter((h) => h.id === n!.id || tieneDocumentos(h));
  });

  protected ruta(slug: string): string {
    return rutaSeccion(slug);
  }
}
