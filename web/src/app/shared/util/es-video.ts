import { ArchivoPublico } from '../models/archivo-publico';

/** Video según el tipo validado por contenido (por ahora solo MP4). */
export function esVideo(a: Pick<ArchivoPublico, 'tipoValidado'>): boolean {
  return (a.tipoValidado ?? '').toLowerCase() === 'mp4';
}
