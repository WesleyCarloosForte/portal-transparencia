import { claveLector, CARGADORES_LECTOR } from './selector-lector';

describe('selector de lector', () => {
  it.each([
    ['pdf', 'pdf'], ['csv', 'csv'], ['png', 'imagen'], ['jpeg', 'imagen'], ['svg', 'imagen'], ['mp4', 'video'],
    ['xls', 'sin-vista'], ['xlsx', 'sin-vista'], ['pptx', 'sin-vista'], ['zip', 'sin-vista'], ['', 'sin-vista'],
  ])('%s -> %s', (tipo, esperado) => {
    expect(claveLector(tipo)).toBe(esperado);
  });

  it('no distingue mayúsculas y tolera nulos', () => {
    expect(claveLector('PDF')).toBe('pdf');
    expect(claveLector(null)).toBe('sin-vista');
    expect(claveLector(undefined)).toBe('sin-vista');
  });

  it('cada clave tiene cargador diferido', () => {
    expect(Object.keys(CARGADORES_LECTOR).sort()).toEqual(['csv', 'imagen', 'pdf', 'sin-vista', 'video']);
  });
});
