import { HttpErrorResponse } from '@angular/common/http';
import { ProblemDetails } from './problem-details';

const MENSAJES_POR_CODIGO: Record<string, string> = {
  codificacion_no_confirmada: 'El archivo CSV no está en UTF-8 (parece Windows-1252). Confirme la codificación Windows-1252 y vuelva a intentar subirlo.',
  csrf_invalido: 'La verificación de seguridad (CSRF) falló o caducó. Recargue la página e intente nuevamente.',
  version_desactualizada: 'Alguien modificó este registro antes que usted. Recargue la versión vigente sin perder lo que escribió e intente nuevamente.',
  transicion_invalida: 'La acción solicitada no es válida en el estado actual. Recargue la página para ver el estado vigente.',
  estado_terminal: 'La publicación está archivada y no admite más cambios.',
  trabajo_abierto: 'Ya existe una versión de trabajo abierta. Solo se puede crear una nueva versión desde una publicación vigente.',
  ciclo_modulos: 'El módulo superior elegido formaría un ciclo en la jerarquía. Elija otro módulo superior.',
  ya_archivado: 'Este módulo ya fue archivado y no admite modificaciones.',
  slug_duplicado: 'Ya existe otro módulo con ese identificador en la dirección web. Elija uno diferente.',
  conflicto: 'Alguien modificó este registro o la acción no es válida en su estado actual. Recargue para ver la versión vigente; lo que escribió se conserva.',
  archivo_demasiado_grande: 'El archivo es demasiado grande. El máximo permitido es de 200 MB.',
  limite_peticiones: 'Demasiados intentos en poco tiempo. Espere unos minutos antes de volver a intentar.',
};

function extraerProblemDetails(error: unknown): ProblemDetails | null {
  if (!error) return null;
  if (typeof error === 'object') return error as ProblemDetails;
  if (typeof error === 'string' && error.trim().startsWith('{')) {
    try {
      const parsed = JSON.parse(error);
      return parsed && typeof parsed === 'object' ? (parsed as ProblemDetails) : null;
    } catch {
      return null;
    }
  }
  return null;
}

function detallesDe(pd: ProblemDetails | null): string[] {
  if (!pd?.errors || typeof pd.errors !== 'object') return [];
  return Object.values(pd.errors).flat().filter((x): x is string => typeof x === 'string' && x.trim().length > 0);
}

/** Obtiene el código estable de negocio (`extensions.codigo`) desde un error HTTP RFC 9457. */
export function codigoDeError(err: unknown): string | null {
  if (!(err instanceof HttpErrorResponse)) return null;
  const pd = extraerProblemDetails(err.error);
  if (!pd) return null;
  const directo = typeof pd.codigo === 'string' ? pd.codigo.trim() : '';
  if (directo) return directo;
  const enExt = pd.extensions && typeof pd.extensions === 'object' ? pd.extensions['codigo'] : undefined;
  return typeof enExt === 'string' && enExt.trim() ? enExt.trim() : null;
}

/** Traduce un error HTTP a un mensaje comprensible para la ciudadanía, sin exponer detalles internos. */
export function mensajeDeError(err: unknown, porDefecto = 'No se pudo completar la operación. Intente nuevamente.'): string {
  if (!(err instanceof HttpErrorResponse)) return porDefecto;
  if (err.status === 0) return 'No hay conexión con el servidor. Verifique su red e intente nuevamente.';

  const pd = extraerProblemDetails(err.error);
  const codigo = codigoDeError(err);
  const detalles = detallesDe(pd);

  if (codigo) {
    if (codigo === 'validacion') {
      if (detalles.length > 0) return detalles.join(' ');
      return pd?.detail || 'Los datos enviados no son válidos. Revise el formulario e intente nuevamente.';
    }
    if (codigo === 'archivo_invalido') {
      if (detalles.length > 0) return `El archivo no es válido. ${detalles.join(' ')}`;
      return pd?.detail || 'El archivo no es válido o su contenido no coincide con el formato permitido.';
    }
    if (codigo in MENSAJES_POR_CODIGO) return MENSAJES_POR_CODIGO[codigo];
  }

  switch (err.status) {
    case 401:
      return 'Credenciales inválidas o sesión vencida.';
    case 403:
      return 'No tiene permiso para realizar esta acción. Lo que escribió se conserva.';
    case 404:
      return 'No se encontró lo que busca. Puede que ya no exista.';
    case 409:
      return MENSAJES_POR_CODIGO['conflicto'];
    case 413:
      return 'El archivo es demasiado grande. El máximo es de 200 MB.';
    case 423:
      return 'La cuenta está bloqueada temporalmente por intentos fallidos. Intente nuevamente más tarde.';
    case 429:
      return 'Demasiados intentos. Espere unos minutos antes de volver a intentar.';
  }
  if (err.status === 400) {
    if (detalles.length > 0) return detalles.join(' ');
    return pd?.detail || 'Los datos enviados no son válidos. Revise el formulario e intente nuevamente.';
  }
  if (pd) {
    if (detalles.length > 0) return detalles.join(' ');
    if (pd.detail) return pd.detail;
    if (pd.title) return pd.title;
  }
  return err.status >= 500 ? 'Error del servidor. Intente nuevamente más tarde.' : porDefecto;
}
