export interface FiltrosPublicacionesAdmin {
  pagina: number;
  tamano: number;
  estado?: string;
  moduloId?: string;
  anioPeriodo?: number | null;
  q?: string;
}
