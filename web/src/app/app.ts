import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { filter } from 'rxjs';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <a class="saltar-contenido" href="#contenido" (click)="enfocarContenido($event)">Saltar al contenido principal</a>
    <router-outlet />
  `,
})
export class App {
  private readonly router = inject(Router);

  constructor() {
    // Tras cada navegación, mover el foco al contenido para lectores de pantalla y teclado (WCAG 2.4.3).
    this.router.events
      .pipe(
        filter((e): e is NavigationEnd => e instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe(() => queueMicrotask(() => document.getElementById('contenido')?.focus({ preventScroll: false })));
  }

  protected enfocarContenido(ev: Event): void {
    ev.preventDefault();
    document.getElementById('contenido')?.focus();
  }
}
