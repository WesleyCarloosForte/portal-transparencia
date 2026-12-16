import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

/** Fabrica de guard por permiso. La autorizacion real se aplica en la API; esto solo evita vistas inutiles. */
export function permissionGuard(permiso: string): CanActivateFn {
  return () => {
    const auth = inject(AuthService);
    const router = inject(Router);
    if (!auth.autenticado()) return router.createUrlTree(['/admin/ingresar']);
    return auth.tienePermiso(permiso) ? true : router.createUrlTree(['/admin/acceso-denegado']);
  };
}
