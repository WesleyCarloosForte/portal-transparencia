import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { VistaPreviaCsv } from '../models/vista-previa-csv';

/** Vista previa del CSV: encabezado, primeras filas, codificación y advertencia de fórmulas. No altera el archivo. */
@Component({
  selector: 'app-vista-previa-csv-tabla',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @let v = vista();
    <p class="ayuda">Codificación: {{ v.codificacion }} · Separador: "{{ v.separador }}" · Se muestran las primeras {{ v.filas.length }} filas.</p>
    @if (v.advertenciaFormulas) {
      <p class="alerta alerta-aviso" role="alert">
        Atención: {{ v.celdasConFormula }} {{ v.celdasConFormula === 1 ? 'celda empieza' : 'celdas empiezan' }} con =, +, -, @ o un carácter de control. Al abrir el archivo en una planilla
        podrían ejecutarse como fórmulas. El archivo no se modifica.
      </p>
    }
    <div class="tabla-scroll" tabindex="0" role="region" aria-label="Vista previa del archivo CSV">
      <table>
        <caption class="solo-lectores">Primeras filas del archivo</caption>
        <thead><tr>@for (c of v.encabezado; track $index) { <th scope="col">{{ c }}</th> }</tr></thead>
        <tbody>
          @for (fila of v.filas; track $index) {
            <tr>@for (celda of fila; track $index) { <td>{{ celda }}</td> }</tr>
          }
        </tbody>
      </table>
    </div>
  `,
})
export class VistaPreviaCsvTabla {
  readonly vista = input.required<VistaPreviaCsv>();
}
