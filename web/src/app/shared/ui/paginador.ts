import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

@Component({
  selector: 'app-paginador',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; }
    .paginador { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: var(--sp-3) var(--sp-4); margin-top: var(--sp-6); padding-top: var(--sp-4); border-top: 1px solid var(--color-borde-suave); }
    @media (max-width: 30rem) { .btn { flex: 1; } span { order: -1; flex-basis: 100%; text-align: center; } }
    span { color: var(--color-texto-suave); font-size: var(--fs-chico); }
  `,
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
