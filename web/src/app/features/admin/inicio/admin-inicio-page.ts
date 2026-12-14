import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { AuthService } from '../../../core/auth/auth.service';

@Component({
  selector: 'app-admin-inicio-page',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Panel de administración</h1>
    <p>Sesión iniciada como {{ auth.usuario()?.nombre }}.</p>
    <p>Roles: {{ auth.usuario()?.roles?.join(', ') || 'sin roles asignados' }}</p>
  `,
})
export class AdminInicioPage {
  protected readonly auth = inject(AuthService);
}
