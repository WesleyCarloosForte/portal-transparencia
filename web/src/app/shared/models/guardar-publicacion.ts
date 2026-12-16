import { ArchivoAdjuntoRequest } from './archivo-adjunto-request';

/** Cuerpo de POST (sin versionEsperada) y PUT (con versionEsperada = tokenConcurrencia). */
export interface GuardarPublicacion {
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
  modulosIds: string[];
  archivos: ArchivoAdjuntoRequest[];
  versionEsperada: number | null;
}
