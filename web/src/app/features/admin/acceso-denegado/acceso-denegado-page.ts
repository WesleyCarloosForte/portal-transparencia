import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-acceso-denegado-page',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Acceso denegado</h1>
    <p>Su cuenta no tiene permiso para ver esta sección.</p>
    <p><a routerLink="/admin">Volver al panel</a></p>
  `,
})
export class AccesoDenegadoPage {}
