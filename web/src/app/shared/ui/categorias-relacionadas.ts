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
    section { margin: 0 0 var(--sp-5); }
    h2 { font-size: 1rem; margin: 0 0 var(--sp-2); }
    ul { list-style: none; margin: 0; padding: 0; }
    li { border-bottom: 1px solid var(--color-borde-suave); }
    li:last-child { border-bottom: 0; }
    a { display: flex; justify-content: space-between; align-items: center; gap: var(--sp-4); min-height: 3rem; padding: var(--sp-1) 0; color: var(--color-texto); text-decoration: none; overflow-wrap: anywhere; }
    a:hover span:first-child { text-decoration: underline; }
    a[aria-current='page'] { font-weight: 600; color: var(--color-primario); }
    .cuenta { flex: none; font-size: .9375rem; color: var(--color-texto-suave); font-variant-numeric: tabular-nums; }
  `,
  template: `
    @if (modo() !== 'hermanas' && hijas().length > 0) {
      <section aria-labelledby="cat-hijas">
        <h2 id="cat-hijas">Categorías de {{ nodo()?.nombre }}</h2>
        <ul>
          @for (c of hijas(); track c.id) {
            <li><a [routerLink]="ruta(c.slug)"><span>{{ c.nombre }}</span> @if (c.totalPublicaciones !== undefined) { <span class="cuenta" [attr.aria-label]="c.totalPublicaciones + (c.totalPublicaciones === 1 ? ' documento' : ' documentos')">{{ c.totalPublicaciones }}</span> }</a></li>
          }
        </ul>
      </section>
    }
    @if (modo() !== 'hijas' && hermanas().length > 1) {
      <section aria-labelledby="cat-hermanas">
        <h2 id="cat-hermanas">Más en {{ nodo()?.padre?.nombre }}</h2>
        <ul>
          @for (c of hermanas(); track c.id) {
            <li><a [routerLink]="ruta(c.slug)" [attr.aria-current]="c.id === nodo()?.id ? 'page' : null"><span>{{ c.nombre }}</span></a></li>
          }
        </ul>
      </section>
    }
  `,
})
export class CategoriasRelacionadas {
  readonly nodo = input<NodoModulo | null>(null);
  /** Qué mostrar: las categorías del grupo, las hermanas de la categoría o ambas. */
  readonly modo = input<'hijas' | 'hermanas' | 'ambas'>('ambas');

  protected readonly hijas = computed(() => (this.nodo()?.hijos ?? []).filter(tieneDocumentos));
  protected readonly hermanas = computed(() => {
    const n = this.nodo();
    return (n?.padre?.hijos ?? []).filter((h) => h.id === n!.id || tieneDocumentos(h));
  });

  protected ruta(slug: string): string {
    return rutaSeccion(slug);
  }
}
