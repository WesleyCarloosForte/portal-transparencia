import { fechaDocumentoTexto, nombreMes } from './fecha-documento';

describe('fechaDocumentoTexto', () => {
  it('escribe la fecha original con el mes en palabras', () => {
    expect(fechaDocumentoTexto('2025-09-04', 2024)).toBe('4 de setiembre de 2025');
  });
  it('sin fecha usa el año', () => {
    expect(fechaDocumentoTexto(null, 2024)).toBe('2024');
  });
  it('sin fecha ni año dice que no fue informada', () => {
    expect(fechaDocumentoTexto(null, null)).toBe('Fecha no informada');
    expect(fechaDocumentoTexto('basura', undefined)).toBe('Fecha no informada');
  });
  it('nombra los meses', () => {
    expect(nombreMes(1)).toBe('enero');
    expect(nombreMes(13)).toBe('');
  });
});
