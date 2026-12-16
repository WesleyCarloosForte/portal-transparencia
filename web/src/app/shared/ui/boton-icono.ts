import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { ICONOS_VISOR, NombreIcono } from './iconos-visor';

/**
 * Botón (o enlace de descarga) con icono de 20 px, fondo transparente y resalte suave al pasar el cursor o recibir foco.
 * El área de toque (32 px, 40 px en pantallas táctiles) se logra con espacio transparente. Lleva aria-label y title.
 * Nunca muestra texto: `etiqueta` es el aria-label (con el nombre del archivo en la lista) y `titulo` el tooltip corto.
 */
@Component({
  selector: 'app-boton-icono',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: inline-flex; flex: none; }
    .bi { display: inline-flex; align-items: center; justify-content: center; min-width: 2rem; height: 2rem; padding: 0 .3rem; border: 0; border-radius: 6px;
      background: transparent; color: var(--color-primario); line-height: 1; text-decoration: none; cursor: pointer; }
    .bi:hover:not(:disabled):not([aria-disabled='true']) { background: rgba(31, 78, 121, .12); }
    .bi:focus-visible { outline: 2px solid var(--color-foco); outline-offset: 0; background: rgba(31, 78, 121, .12); }
    .bi:disabled { opacity: .4; cursor: default; }
    svg { width: 20px; height: 20px; flex: none; fill: none; stroke: currentColor; stroke-width: 2; stroke-linecap: round; stroke-linejoin: round; }
    @media (pointer: coarse) { .bi { min-width: 2.5rem; height: 2.5rem; } }
  `,
  template: `
    @if (href(); as destino) {
      <a class="bi" [href]="destino" [attr.download]="descarga() ? '' : null" [attr.aria-label]="etiqueta()" [title]="titulo() || etiqueta()">
        <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path [attr.d]="trazo()" /></svg>
      </a>
    } @else {
      <button type="button" class="bi" [disabled]="deshabilitado()" [attr.aria-label]="etiqueta()" [title]="titulo() || etiqueta()" (click)="pulsado.emit($event)">
        <svg viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path [attr.d]="trazo()" /></svg>
      </button>
    }
  `,
})
export class BotonIcono {
  readonly icono = input.required<NombreIcono>();
  readonly etiqueta = input.required<string>();
  /** Tooltip corto (por defecto, la etiqueta). */
  readonly titulo = input<string>('');
  readonly href = input<string | null>(null);
  readonly descarga = input(false);
  readonly deshabilitado = input(false);
  readonly pulsado = output<Event>();

  protected readonly trazo = computed(() => ICONOS_VISOR[this.icono()]);
}
