/** Filtros que acepta GET /api/publico/publicaciones/filtros. */
export interface ConsultaFiltrosPublicos {
  q?: string;
  moduloSlug?: string;
  anioPeriodo?: number | null;
  mes?: number | null;
  tipoDocumento?: string;
  dependencia?: string;
}
