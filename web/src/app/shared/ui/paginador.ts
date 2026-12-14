import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

@Component({
  selector: 'app-paginador',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <nav class="paginador" aria-label="Paginación">
      <button type="button" class="btn btn-secundario" (click)="cambiar.emit(pagina() - 1)" [disabled]="pagina() <= 1">Anterior</button>
      <span aria-live="polite">Página {{ pagina() }} de {{ totalPaginas() }} ({{ total() }} registros)</span>
      <button type="button" class="btn btn-secundario" (click)="cambiar.emit(pagina() + 1)" [disabled]="pagina() >= totalPaginas()">Siguiente</button>
    </nav>
  `,
})
export class Paginador {
  readonly pagina = input.required<number>();
  readonly tamano = input.required<number>();
  readonly total = input.required<number>();
  readonly cambiar = output<number>();
  readonly totalPaginas = computed(() => Math.max(1, Math.ceil(this.total() / this.tamano())));
}
