import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/** Título de página (h1) con una bajada opcional, sobre fondo verde claro. */
@Component({
  selector: 'app-encabezado-pagina',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; background: var(--color-superficie); border-bottom: 1px solid var(--color-borde-suave); }
    .interior { max-width: var(--ancho-publico); margin: 0 auto; padding: 2rem var(--espacio) 1.75rem; }
    h1 { margin: 0; font-size: clamp(1.75rem, 1.4rem + 1.4vw, 2.5rem); color: var(--color-profundo); overflow-wrap: anywhere; }
    p { margin: .6rem 0 0; max-width: 42rem; font-size: 1.1rem; }
  `,
  template: `
    <div class="interior">
      <h1>{{ titulo() }}</h1>
      @if (bajada(); as b) { <p>{{ b }}</p> }
    </div>
  `,
})
export class EncabezadoPagina {
  readonly titulo = input.required<string>();
  readonly bajada = input<string | undefined>();
}
