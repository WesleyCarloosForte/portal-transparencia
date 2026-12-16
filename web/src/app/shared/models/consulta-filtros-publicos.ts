/** Filtros que acepta GET /api/publico/publicaciones/filtros. */
export interface ConsultaFiltrosPublicos {
  q?: string;
  moduloSlug?: string;
  /** Deja fuera las publicaciones que estén en este módulo. */
  excluirModuloSlug?: string;
  anioPeriodo?: number | null;
  mes?: number | null;
  tipoDocumento?: string;
  dependencia?: string;
}
