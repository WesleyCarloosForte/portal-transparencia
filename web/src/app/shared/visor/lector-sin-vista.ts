import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { ContextoVisor } from './contexto-visor';

/** Formatos sin previsualización (xls, xlsx, pptx y cualquier otro): mensaje claro; la descarga queda en el pie del modal. */
@Component({
  selector: 'app-lector-sin-vista',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; padding: 1.5rem 1rem; }
    .caja { max-width: 32rem; margin: 2rem auto; text-align: center; }
    h3 { font-size: 1.15rem; margin: 0 0 .5rem; }
    p { margin: .25rem 0; color: var(--color-texto-suave); overflow-wrap: anywhere; }
  `,
  template: `
    <div class="caja" role="status">
      <h3>Este formato no se puede previsualizar</h3>
      <p>El archivo «{{ contexto().nombre }}» ({{ contexto().tipoValidado.toUpperCase() }}) se puede abrir en su dispositivo después de descargarlo.</p>
      <p>Use el botón «Descargar» de abajo.</p>
    </div>
  `,
})
export class LectorSinVista {
  readonly contexto = input.required<ContextoVisor>();
}
