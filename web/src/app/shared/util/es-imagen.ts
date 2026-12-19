import { ArchivoPublico } from '../models/archivo-publico';

const TIPOS_IMAGEN = ['png', 'jpeg', 'svg'];

/** Imagen según el tipo validado por contenido (el mismo criterio del visor). */
export function esImagen(a: Pick<ArchivoPublico, 'tipoValidado'>): boolean {
  return TIPOS_IMAGEN.includes((a.tipoValidado ?? '').toLowerCase());
}
