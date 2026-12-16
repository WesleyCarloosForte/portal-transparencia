import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { CabeceraPublica } from './cabecera-publica';
import { PiePublico } from './pie-publico';

/** Estructura común de todas las rutas públicas (incluida la 404): cabecera, contenido (cada página trae su main#contenido) y pie. */
@Component({
  selector: 'app-layout-publico',
  imports: [RouterOutlet, CabeceraPublica, PiePublico],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="pagina-publica">
      <app-cabecera-publica />
      <router-outlet />
      <app-pie-publico />
    </div>
  `,
})
export class LayoutPublico {}
