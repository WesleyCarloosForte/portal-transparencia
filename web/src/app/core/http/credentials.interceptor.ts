import { HttpInterceptorFn } from '@angular/common/http';
import { API_BASE } from './api-config';

/** Envia las cookies de sesion en toda llamada a la API. Nunca se manejan tokens en JS ni en localStorage. */
export const credentialsInterceptor: HttpInterceptorFn = (req, next) =>
  req.url.startsWith(API_BASE) ? next(req.clone({ withCredentials: true })) : next(req);
