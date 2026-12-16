/** Página de un CSV publicado (respuesta de GET .../archivos/{id}/csv). Las celdas son siempre texto. */
export interface PaginaCsvPublica {
  archivoId: string;
  codificacion: string;
  separador: string;
  encabezados: string[];
  filas: string[][];
  pagina: number;
  tamano: number;
  totalFilas: number;
  totalPaginas: number;
}
