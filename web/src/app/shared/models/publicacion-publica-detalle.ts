import { ArchivoPublico } from './archivo-publico';
import { ModuloReferencia } from './modulo-referencia';
import { VersionPublica } from './version-publica';

/** `estado` público: "publicada" | "retirada". Si es "retirada" no se muestra descarga ni motivo. */
export interface PublicacionPublicaDetalle {
  id: string;
  slugId: string;
  estado: string;
  titulo: string;
  resumen: string | null;
  referencia: string | null;
  procedencia: string | null;
  tipoDocumento: string | null;
  dependencia: string | null;
  fechaDocumento: string | null;
  tipoPeriodo: string | null;
  anioPeriodo: number | null;
  numeroPeriodo: number | null;
  version: number;
  publicadoEnUtc: string;
  modulos: ModuloReferencia[];
  archivos: ArchivoPublico[];
  historial: VersionPublica[];
}
