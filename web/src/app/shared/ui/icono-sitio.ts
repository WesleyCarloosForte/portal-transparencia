import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { ICONOS_SITIO, NombreIconoSitio } from './iconos-sitio';

/** Icono decorativo del sitio público (el texto accesible lo aporta el botón o enlace que lo contiene). */
@Component({
  selector: 'app-icono-sitio',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: inline-flex; flex: none; }
    svg { width: 1.25rem; height: 1.25rem; fill: none; stroke: currentColor; stroke-width: 2; stroke-linecap: round; stroke-linejoin: round; }
  `,
  template: `<svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path [attr.d]="trazo()" /></svg>`,
})
export class IconoSitio {
  readonly nombre = input.required<NombreIconoSitio>();
  protected readonly trazo = computed(() => ICONOS_SITIO[this.nombre()]);
}
