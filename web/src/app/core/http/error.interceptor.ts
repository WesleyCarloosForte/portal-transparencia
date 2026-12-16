import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { API_BASE } from './api-config';

const RUTAS_SIN_REDIRECCION = [`${API_BASE}/auth/login`, `${API_BASE}/auth/me`, `${API_BASE}/auth/csrf`];

/**
 * 401 en una llamada protegida: la sesion vencio, se limpia el estado y se lleva al login.
 * 403 lleva a la pagina de acceso denegado. 423 y demas errores los maneja cada vista.
 */
export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  return next(req).pipe(
    catchError((err: unknown) => {
      if (err instanceof HttpErrorResponse && req.url.startsWith(API_BASE)) {
        const exenta = RUTAS_SIN_REDIRECCION.some((r) => req.url.startsWith(r));
        if (err.status === 401 && !exenta) {
          auth.limpiarSesion();
          void router.navigate(['/admin/ingresar'], { queryParams: { returnUrl: router.url } });
        } else if (err.status === 403 && !exenta) {
          void router.navigate(['/admin/acceso-denegado']);
        }
      }
      return throwError(() => err);
    }),
  );
};
