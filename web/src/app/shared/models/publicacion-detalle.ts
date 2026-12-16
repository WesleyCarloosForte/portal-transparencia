import { ArchivoAdjunto } from './archivo-adjunto';
import { ModuloReferencia } from './modulo-referencia';
import { Revision } from './revision';

/** Contrato PublicacionDetalleDto (versión de trabajo). */
export interface PublicacionDetalle {
  id: string;
  slugId: string;
  titulo: string;
  resumen: string | null;
  referencia: string | null;
  procedencia: string | null;
  tipoDocumento: string | null;
  dependencia: string | null;
  /** Fecha sin hora, yyyy-MM-dd. */
  fechaDocumento: string | null;
  tipoPeriodo: string | null;
  anioPeriodo: number | null;
  numeroPeriodo: number | null;
  estado: string;
  versionActual: number;
  versionPublicada: number | null;
  publicadoEnUtc: string | null;
  activo: boolean;
  /** Es lo que se envía como `versionEsperada` (no `versionActual`). */
  tokenConcurrencia: number;
  creadoPor: string;
  editadoPor: string | null;
  creadoEnUtc: string;
  actualizadoEnUtc: string;
  modulos: ModuloReferencia[];
  archivos: ArchivoAdjunto[];
  revisiones: Revision[];
}
