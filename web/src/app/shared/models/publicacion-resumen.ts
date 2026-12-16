export interface PublicacionResumen {
  id: string;
  slugId: string;
  titulo: string;
  tipoDocumento: string | null;
  dependencia: string | null;
  estado: string;
  versionActual: number;
  versionPublicada: number | null;
  tipoPeriodo: string | null;
  anioPeriodo: number | null;
  numeroPeriodo: number | null;
  publicadoEnUtc: string | null;
  activo: boolean;
  tokenConcurrencia: number;
  actualizadoEnUtc: string;
}
