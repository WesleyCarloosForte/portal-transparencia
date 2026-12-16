import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

/** Exige sesion. Si el rol requiere MFA y no lo activo, solo permite /admin/mfa. */
export const authGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  if (!auth.autenticado()) {
    return router.createUrlTree(['/admin/ingresar'], { queryParams: { returnUrl: state.url } });
  }
  if (auth.requiereConfigurarMfa() && !state.url.startsWith('/admin/mfa')) {
    return router.createUrlTree(['/admin/mfa']);
  }
  return true;
};
