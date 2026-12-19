import { ModuloPublico } from '../models/modulo-publico';
import { ancestros, buscarNodo, construirArbol, tieneDocumentos } from './arbol-modulos';

const m = (id: string, parentId: string | null, orden = 1, nombre = id, total?: number): ModuloPublico =>
  ({ id, parentId, slug: id, nombre, descripcion: null, orden, totalPublicaciones: total });

describe('construirArbol', () => {
  it('arma raíces e hijos ordenados por orden y luego por nombre', () => {
    const arbol = construirArbol([m('b', 'g', 2), m('a2', 'g', 1, 'Zeta'), m('a1', 'g', 1, 'Alfa'), m('g', null, 5), m('s', null, 1)]);
    expect(arbol.map((n) => n.slug)).toEqual(['s', 'g']);
    expect(arbol[1].hijos.map((n) => n.slug)).toEqual(['a1', 'a2', 'b']);
    expect(arbol[1].hijos[0].padre).toBe(arbol[1]);
  });

  it('un parentId inexistente o a sí mismo deja al módulo como raíz', () => {
    const arbol = construirArbol([m('x', 'no-existe'), m('y', 'y')]);
    expect(arbol.map((n) => n.slug).sort()).toEqual(['x', 'y']);
  });

  it('tolera ciclos: ninguno se pierde ni se repite', () => {
    const arbol = construirArbol([m('a', 'b', 1), m('b', 'c', 2), m('c', 'a', 3)]);
    expect(arbol).toHaveLength(1);
    // El vínculo que cerraría el ciclo (c -> a) se descarta: c queda como raíz y la cadena sigue c > b > a.
    expect(arbol[0].slug).toBe('c');
    expect(arbol[0].hijos[0].slug).toBe('b');
    expect(arbol[0].hijos[0].hijos[0].slug).toBe('a');
    expect(arbol[0].hijos[0].hijos[0].hijos).toEqual([]);
    expect(buscarNodo(arbol, 'c')).not.toBeNull();
  });

  it('admite profundidad arbitraria y entrega la cadena de ancestros', () => {
    const arbol = construirArbol([m('r', null), m('n1', 'r'), m('n2', 'n1'), m('n3', 'n2')]);
    const hoja = buscarNodo(arbol, 'n3')!;
    expect(ancestros(hoja).map((n) => n.slug)).toEqual(['r', 'n1', 'n2']);
    expect(buscarNodo(arbol, 'nada')).toBeNull();
  });

  it('lista vacía y ids repetidos no rompen', () => {
    expect(construirArbol([])).toEqual([]);
    expect(construirArbol([m('a', null), m('a', null)])).toHaveLength(1);
  });
});

describe('tieneDocumentos', () => {
  it('oculta solo cuando la API informa cero', () => {
    expect(tieneDocumentos(m('a', null, 1, 'a', 0))).toBe(false);
    expect(tieneDocumentos(m('a', null, 1, 'a', 3))).toBe(true);
    expect(tieneDocumentos(m('a', null))).toBe(true);
  });
});
