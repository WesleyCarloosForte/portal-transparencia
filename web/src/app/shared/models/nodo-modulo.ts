import { ModuloPublico } from './modulo-publico';

/** Módulo dentro del árbol armado desde la lista plana: conoce a su padre y a sus hijos ordenados. */
export interface NodoModulo extends ModuloPublico {
  padre: NodoModulo | null;
  hijos: NodoModulo[];
}
