import { FechaPyPipe } from './fecha-py.pipe';

describe('FechaPyPipe', () => {
  const pipe = new FechaPyPipe();
  it('devuelve guion sin dato o con fecha invalida', () => {
    expect(pipe.transform(null)).toBe('-');
    expect(pipe.transform('no-es-fecha')).toBe('-');
  });
  it('convierte UTC a America/Asuncion (UTC-3 en enero; el offset lo resuelve la base tz del runtime)', () => {
    expect(pipe.transform('2026-01-15T15:00:00Z')).toContain('12:00:00');
  });
});
