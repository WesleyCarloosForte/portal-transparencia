import { DestroyRef, Injectable, TemplateRef, effect, inject, signal } from '@angular/core';

/**
 * Cada lector declara sus controles (página, zoom...) en un <ng-template #controles>; el modal los dibuja en su única
 * barra delgada (o en una barra flotante en pantallas angostas). Así todos los lectores comparten el mismo lugar.
 */
@Injectable()
export class RanuraControlesVisor {
  readonly plantilla = signal<TemplateRef<unknown> | null>(null);
}

/** Llamar en el constructor/inicializador de un lector con su `viewChild<TemplateRef<unknown>>('controles')`. */
export function registrarControles(plantilla: () => TemplateRef<unknown> | undefined): void {
  const ranura = inject(RanuraControlesVisor, { optional: true });
  let actual: TemplateRef<unknown> | null = null;
  effect(() => {
    const p = plantilla() ?? null;
    if (p && ranura) { actual = p; ranura.plantilla.set(p); }
  });
  inject(DestroyRef).onDestroy(() => { if (ranura && actual && ranura.plantilla() === actual) ranura.plantilla.set(null); });
}
