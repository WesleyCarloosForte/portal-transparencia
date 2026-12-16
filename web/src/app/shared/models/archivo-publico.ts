export interface ArchivoPublico {
  archivoId: string;
  orden: number;
  etiqueta: string | null;
  nombre: string;
  tipoValidado: string;
  tamanoBytes: number;
  sha256: string;
}
