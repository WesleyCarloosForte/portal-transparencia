/** Opción de un filtro con su cantidad de documentos (OpcionFiltroDto). */
export interface OpcionFiltro<T> {
  valor: T;
  total: number;
}
