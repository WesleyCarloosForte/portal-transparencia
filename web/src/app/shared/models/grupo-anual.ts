import { PublicacionPublicaResumen } from './publicacion-publica-resumen';

/** Publicaciones consecutivas del mismo año de período; `anio` es null para "Sin período informado". */
export interface GrupoAnual {
  anio: number | null;
  items: PublicacionPublicaResumen[];
}
