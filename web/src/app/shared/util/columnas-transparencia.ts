import { ColumnaTransparencia } from '../models/columna-transparencia';
import { NodoModulo } from '../models/nodo-modulo';
import { SECCION_NOTICIAS } from '../../features/home/portada-noticias';
import { tieneDocumentos } from './arbol-modulos';

/**
 * Agrupa las raíces para el menú y el índice: una columna por grupo (con sus categorías con documentos) y, al final, una
 * columna sin grupo con las raíces que no tienen hijos. Excluye noticias (tiene entrada propia) y lo que no tiene documentos.
 */
export function columnasTransparencia(raices: readonly NodoModulo[]): ColumnaTransparencia[] {
  const columnas: ColumnaTransparencia[] = [];
  const sueltas: NodoModulo[] = [];
  for (const r of raices) {
    if (r.slug === SECCION_NOTICIAS || !tieneDocumentos(r)) continue;
    const categorias = r.hijos.filter((h) => tieneDocumentos(h));
    if (r.hijos.length === 0) sueltas.push(r);
    else if (categorias.length > 0) columnas.push({ grupo: r, categorias });
  }
  if (sueltas.length > 0) columnas.push({ grupo: null, categorias: sueltas });
  return columnas;
}
