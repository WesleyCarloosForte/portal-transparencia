import { NodoModulo } from './nodo-modulo';

/** Un grupo de categorías para menú e índice. `grupo` es null en la columna de módulos raíz sin hijos. */
export interface ColumnaTransparencia {
  grupo: NodoModulo | null;
  categorias: NodoModulo[];
}
