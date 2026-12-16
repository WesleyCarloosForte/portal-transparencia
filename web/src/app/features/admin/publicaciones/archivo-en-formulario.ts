/** Archivo adjunto tal como se edita en el formulario. */
export interface ArchivoEnFormulario {
  archivoId: string;
  nombre: string;
  tipoValidado: string;
  tamanoBytes: number;
  etiqueta: string;
  /** Solo CSV. */
  codificacion: string | null;
  /** Un CSV en Windows-1252 exige confirmar que se vio la vista previa. */
  revisado: boolean;
}
