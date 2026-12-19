export interface FiltrosPublicacionesPublicas {
  pagina: number;
  tamano: number;
  moduloSlug?: string;
  /** Deja fuera las publicaciones que estén en este módulo. */
  excluirModuloSlug?: string;
  anioPeriodo?: number | null;
  numeroPeriodo?: number | null;
  q?: string;
  mes?: number | null;
  tipoDocumento?: string;
  /** `periodo` (por omisión) o `fecha` (fecha del documento, para noticias). */
  orden?: 'periodo' | 'fecha';
}
