import { ModuloPublico } from '../models/modulo-publico';
import { NodoModulo } from '../models/nodo-modulo';

const porOrdenYNombre = (a: ModuloPublico, b: ModuloPublico): number =>
  a.orden - b.orden || a.nombre.localeCompare(b.nombre, 'es');

/**
 * Arma el árbol desde la lista plana de módulos. Hermanos ordenados por `orden` y nombre; un `parentId` que no existe
 * (o que apunta a sí mismo) deja al módulo como raíz; un ciclo se corta en el último vínculo que lo cerraría.
 * Admite cualquier profundidad. Devuelve las raíces.
 */
export function construirArbol(modulos: readonly ModuloPublico[]): NodoModulo[] {
  const ordenados = [...modulos].sort(porOrdenYNombre);
  const nodos = new Map<string, NodoModulo>();
  for (const m of ordenados) if (!nodos.has(m.id)) nodos.set(m.id, { ...m, padre: null, hijos: [] });
  const lista = [...nodos.values()]; // conserva el orden de inserción: ya ordenado

  for (const n of lista) {
    const p = n.parentId && n.parentId !== n.id ? nodos.get(n.parentId) : undefined;
    if (p && !esAncestroOIgual(n, p)) n.padre = p;
  }
  for (const n of lista) n.padre?.hijos.push(n);
  return lista.filter((n) => !n.padre);
}

/** Verdadero si `candidato` está en la cadena de `desde` hacia la raíz (incluido `desde`). */
function esAncestroOIgual(candidato: NodoModulo, desde: NodoModulo): boolean {
  for (let n: NodoModulo | null = desde; n; n = n.padre) if (n === candidato) return true;
  return false;
}

/** Busca un nodo por slug en todo el árbol. */
export function buscarNodo(raices: readonly NodoModulo[], slug: string): NodoModulo | null {
  for (const r of raices) {
    if (r.slug === slug) return r;
    const h = buscarNodo(r.hijos, slug);
    if (h) return h;
  }
  return null;
}

/** Cadena de ancestros desde la raíz hasta el padre directo (sin incluir el nodo). */
export function ancestros(nodo: NodoModulo): NodoModulo[] {
  const cadena: NodoModulo[] = [];
  for (let p = nodo.padre; p; p = p.padre) cadena.unshift(p);
  return cadena;
}

/** Un módulo se muestra salvo que la API informe expresamente cero documentos. */
export const tieneDocumentos = (m: ModuloPublico): boolean => (m.totalPublicaciones ?? 1) > 0;
