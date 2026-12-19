import { ModuloPublico } from '../models/modulo-publico';
import { construirArbol } from './arbol-modulos';
import { columnasTransparencia } from './columnas-transparencia';

const m = (id: string, parentId: string | null, orden: number, total: number): ModuloPublico =>
  ({ id, parentId, slug: id, nombre: id, descripcion: null, orden, totalPublicaciones: total });

describe('columnasTransparencia', () => {
  it('una columna por grupo, categorías sin documentos fuera y sueltas al final', () => {
    const arbol = construirArbol([
      m('g1', null, 1, 5), m('c1', 'g1', 1, 5), m('c2', 'g1', 2, 0),
      m('g2', null, 2, 0), m('c3', 'g2', 1, 0),
      m('suelto', null, 3, 2),
      m('noticias-y-actividades', null, 4, 9),
    ]);
    const cols = columnasTransparencia(arbol);
    expect(cols.map((c) => c.grupo?.slug ?? null)).toEqual(['g1', null]);
    expect(cols[0].categorias.map((c) => c.slug)).toEqual(['c1']);
    expect(cols[1].categorias.map((c) => c.slug)).toEqual(['suelto']);
  });
});
