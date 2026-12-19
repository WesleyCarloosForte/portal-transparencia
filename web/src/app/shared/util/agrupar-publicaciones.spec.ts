import { PublicacionPublicaResumen } from '../models/publicacion-publica-resumen';
import { agruparPorAnio, periodoDentroDelAnio } from './agrupar-publicaciones';

const pub = (id: string, anio: number | null, tipo: string | null, numero: number | null) =>
  ({ id, slugId: id, titulo: id, anioPeriodo: anio, tipoPeriodo: tipo, numeroPeriodo: numero }) as PublicacionPublicaResumen;

describe('agruparPorAnio', () => {
  it('agrupa por año respetando el orden de la API y deja sin período al final', () => {
    const g = agruparPorAnio([pub('a', 2026, 'mensual', 9), pub('b', 2026, 'mensual', 8), pub('c', 2025, 'anual', null), pub('d', null, null, null)]);
    expect(g.map((x) => [x.anio, x.items.map((i) => i.id)])).toEqual([[2026, ['a', 'b']], [2025, ['c']], [null, ['d']]]);
  });

  it('los documentos sin año forman un único grupo final "sin período" (anio null)', () => {
    const g = agruparPorAnio([pub('a', 2026, 'mensual', 1), pub('b', null, null, null), pub('c', null, null, null)]);
    expect(g.map((x) => x.anio)).toEqual([2026, null]);
    expect(g[1].items).toHaveLength(2);
  });

  it('lista vacía no genera grupos', () => {
    expect(agruparPorAnio([])).toEqual([]);
  });
});

describe('periodoDentroDelAnio', () => {
  it('escribe el mes en palabras, siempre setiembre', () => {
    expect(periodoDentroDelAnio(pub('a', 2026, 'mensual', 9))).toBe('setiembre');
  });
  it('no inventa mes para otros períodos', () => {
    expect(periodoDentroDelAnio(pub('a', 2026, 'trimestral', 2))).toBe('Trimestre 2');
    expect(periodoDentroDelAnio(pub('a', 2026, 'anual', null))).toBe('Anual');
    expect(periodoDentroDelAnio(pub('a', 2026, 'eventual', null))).toBe('Sin mes informado');
    expect(periodoDentroDelAnio(pub('a', null, null, null))).toBe('Sin período informado');
  });
});
