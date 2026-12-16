import { ArchivoPublico } from '../models/archivo-publico';

/** Quita los archivos repetidos (mismo sha256) y deja el primero. No modifica la lista original ni los datos. */
export function archivosDistintos(archivos: readonly ArchivoPublico[]): ArchivoPublico[] {
  const vistos = new Set<string>();
  return archivos.filter((a) => {
    const clave = a.sha256 ? a.sha256.toLowerCase() : a.archivoId;
    if (vistos.has(clave)) return false;
    vistos.add(clave);
    return true;
  });
}
