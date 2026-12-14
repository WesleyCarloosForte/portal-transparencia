import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-home-page',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <header class="cabecera-publica">
      <p class="marca">Portal de Transparencia - Puerto Adela</p>
    </header>
    <main id="contenido" tabindex="-1" class="contenedor centrado">
      <h1>Portal en construcción</h1>
      <p>
        Este sitio publicará información pública de la institución. Todavía no hay contenido publicado.
      </p>
      <p><a routerLink="/admin/ingresar">Acceso del personal autorizado</a></p>
    </main>
  `,
})
export class HomePage {}
