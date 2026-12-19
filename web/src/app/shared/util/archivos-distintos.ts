import { ArchivoPublico } from '../models/archivo-publico';
import { imagenesSinMiniaturas } from './imagenes-sin-miniaturas';

/** Quita los archivos repetidos (mismo sha256) y las miniaturas de WordPress de una misma foto; deja el primero. No modifica la lista original ni los datos. */
export function archivosDistintos(archivos: readonly ArchivoPublico[]): ArchivoPublico[] {
  const vistos = new Set<string>();
  return imagenesSinMiniaturas(archivos).filter((a) => {
    const clave = a.sha256 ? a.sha256.toLowerCase() : a.archivoId;
    if (vistos.has(clave)) return false;
    vistos.add(clave);
    return true;
  });
}
