import { ArchivoPublico } from './archivo-publico';
import { ModuloReferencia } from './modulo-referencia';
import { PublicacionLetra } from './publicacion-letra';

export interface PublicacionPublicaResumen {
  id: string;
  slugId: string;
  titulo: string;
  resumen: string | null;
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
  letras?: PublicacionLetra[] | null;
}
