import { ArchivoPublico } from '../models/archivo-publico';

const TIPOS_FOTO = ['jpeg', 'png'];

/** Primer archivo (por orden) que sea imagen; null si la publicación no trae foto. */
export function primeraFoto(archivos: ArchivoPublico[] | null | undefined): ArchivoPublico | null {
  return [...(archivos ?? [])].sort((a, b) => a.orden - b.orden).find((a) => TIPOS_FOTO.includes(a.tipoValidado)) ?? null;
}
