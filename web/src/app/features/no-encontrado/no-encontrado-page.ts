import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-no-encontrado-page',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main id="contenido" tabindex="-1" class="contenedor centrado">
      <h1>Página no encontrada</h1>
      <p>La dirección solicitada no existe.</p>
      <p><a routerLink="/">Volver al inicio</a></p>
    </main>
  `,
})
export class NoEncontradoPage {}
