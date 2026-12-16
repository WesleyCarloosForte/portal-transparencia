export interface FiltrosPublicacionesPublicas {
  pagina: number;
  tamano: number;
  moduloSlug?: string;
  anioPeriodo?: number | null;
  numeroPeriodo?: number | null;
  q?: string;
  mes?: number | null;
  tipoDocumento?: string;
  /** `periodo` (por omisión) o `fecha` (fecha del documento, para noticias). */
  orden?: 'periodo' | 'fecha';
}
