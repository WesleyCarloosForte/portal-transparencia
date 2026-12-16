/** Contrato GET /api/admin/archivos/{id}/vista-previa. */
export interface VistaPreviaCsv {
  archivoId: string;
  codificacion: string;
  separador: string;
  encabezado: string[];
  filas: string[][];
  advertenciaFormulas: boolean;
  celdasConFormula: number;
}
