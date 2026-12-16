export interface ArchivoAdjunto {
  archivoId: string;
  orden: number;
  etiqueta: string | null;
  nombreEnPublicacion: string;
  tipoValidado: string;
  tamanoBytes: number;
  sha256: string;
}
