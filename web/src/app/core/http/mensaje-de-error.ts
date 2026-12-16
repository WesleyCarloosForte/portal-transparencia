import { HttpErrorResponse } from '@angular/common/http';
import { ProblemDetails } from './problem-details';

/** Traduce un error HTTP a un mensaje comprensible para la ciudadania, sin exponer detalles internos. */
export function mensajeDeError(err: unknown, porDefecto = 'No se pudo completar la operación. Intente nuevamente.'): string {
  if (!(err instanceof HttpErrorResponse)) return porDefecto;
  switch (err.status) {
    case 0:
      return 'No hay conexión con el servidor. Verifique su red e intente nuevamente.';
    case 401:
      return 'Credenciales inválidas o sesión vencida.';
    case 403:
      return 'No tiene permiso para realizar esta accion.';
    case 423:
      return 'La cuenta está bloqueada temporalmente por intentos fallidos. Intente nuevamente más tarde.';
    case 429:
      return 'Demasiados intentos. Espere unos minutos antes de volver a intentar.';
  }
  const pd = err.error as ProblemDetails | null;
  if (pd && typeof pd === 'object') {
    const detalles = pd.errors ? Object.values(pd.errors).flat() : [];
    if (detalles.length > 0) return detalles.join(' ');
    if (pd.detail) return pd.detail;
    if (pd.title) return pd.title;
  }
  return err.status >= 500 ? 'Error del servidor. Intente nuevamente más tarde.' : porDefecto;
}
