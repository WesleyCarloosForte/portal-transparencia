/** Contrato POST /api/admin/archivos. */
export interface ArchivoSubido {
  id: string;
  sha256: string;
  nombreOriginal: string;
  mimeType: string;
  tipoValidado: string;
  tamanoBytes: number;
  codificacion: string | null;
  scanStatus: string;
  creadoEnUtc: string;
}
