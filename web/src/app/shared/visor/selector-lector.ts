import { Type } from '@angular/core';
import { ClaveLector } from './clave-lector';

/** Tipo validado por contenido (lo informa la API) -> lector. Todo lo no listado cae en 'sin-vista' (solo descarga). */
const LECTOR_POR_TIPO: Readonly<Record<string, ClaveLector>> = {
  pdf: 'pdf',
  csv: 'csv',
  png: 'imagen',
  jpeg: 'imagen',
  svg: 'imagen',
  mp4: 'video',
};

export function claveLector(tipoValidado: string | null | undefined): ClaveLector {
  return LECTOR_POR_TIPO[(tipoValidado ?? '').toLowerCase()] ?? 'sin-vista';
}

/** Carga diferida: cada lector (y pdf.js) viaja en su propio chunk y solo se descarga al abrirse. */
export const CARGADORES_LECTOR: Readonly<Record<ClaveLector, () => Promise<Type<unknown>>>> = {
  pdf: () => import('./lector-pdf').then((m) => m.LectorPdf),
  csv: () => import('./lector-csv').then((m) => m.LectorCsv),
  imagen: () => import('./lector-imagen').then((m) => m.LectorImagen),
  video: () => import('./lector-video').then((m) => m.LectorVideo),
  'sin-vista': () => import('./lector-sin-vista').then((m) => m.LectorSinVista),
};
