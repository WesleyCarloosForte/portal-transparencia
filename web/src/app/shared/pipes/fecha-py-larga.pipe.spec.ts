import { FechaPyLargaPipe } from './fecha-py-larga.pipe';

describe('FechaPyLargaPipe', () => {
  const p = new FechaPyLargaPipe();

  it('muestra el año con 4 dígitos en hora de Paraguay', () => {
    expect(p.transform('2026-03-02T15:00:00Z')).toMatch(/^02\/03\/2026,? 1[12]:00$/);
  });

  it('sin dato o inválido, un guion', () => {
    expect(p.transform(null)).toBe('-');
    expect(p.transform('no es fecha')).toBe('-');
  });
});
