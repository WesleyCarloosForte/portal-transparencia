import { etiquetaTipoDocumento } from './tipo-documento';

describe('etiquetaTipoDocumento', () => {
  it('traduce los tipos conocidos', () => {
    expect(etiquetaTipoDocumento('nomina')).toBe('Nómina');
    expect(etiquetaTipoDocumento('informe_financiero')).toBe('Informe financiero');
  });
  it('arma una etiqueta legible para tipos nuevos y vacíos', () => {
    expect(etiquetaTipoDocumento('plan_anual')).toBe('Plan anual');
    expect(etiquetaTipoDocumento(null)).toBe('Sin tipo informado');
  });
});
