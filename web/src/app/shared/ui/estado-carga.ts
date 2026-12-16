import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

/** Estados de una carga: cargando, error con reintento, vacío o el contenido proyectado. */
@Component({
  selector: 'app-estado-carga',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `:host { display: block; }`,
  template: `
    @if (cargando()) {
      <p role="status">{{ textoCarga() }}</p>
    } @else if (error()) {
      <p class="alerta alerta-error" role="alert">{{ error() }}</p>
      <button type="button" class="btn btn-secundario" (click)="reintentar.emit()">Reintentar</button>
    } @else if (vacio()) {
      <p>{{ textoVacio() }}</p>
    } @else {
      <ng-content />
    }
  `,
})
export class EstadoCarga {
  readonly cargando = input(false);
  readonly error = input<string | null>(null);
  readonly vacio = input(false);
  readonly textoCarga = input('Cargando...');
  readonly textoVacio = input('Todavía no hay información publicada.');
  readonly reintentar = output<void>();
}
