import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';

/** Cabecera neutral del sitio público: texto, sin logo ni marca de campaña. */
@Component({
  selector: 'app-cabecera-publica',
  imports: [RouterLink, RouterLinkActive],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <header class="cabecera-publica cabecera-publica-nav">
      <p class="marca"><a routerLink="/">Portal de Transparencia - Puerto Adela</a></p>
      <nav aria-label="Principal">
        <ul>
          <li><a routerLink="/nominas" routerLinkActive="activo">Nóminas</a></li>
        </ul>
      </nav>
    </header>
  `,
})
export class CabeceraPublica {}
