import { FechaDocumentoPipe } from './fecha-documento.pipe';

describe('FechaDocumentoPipe', () => {
  const pipe = new FechaDocumentoPipe();
  it('formatea la fecha sin correr el dia', () => {
    expect(pipe.transform('2026-03-01')).toBe('01/03/2026');
  });
  it('sin dato muestra un guion', () => {
    expect(pipe.transform(null)).toBe('-');
    expect(pipe.transform('xx')).toBe('-');
  });
});
