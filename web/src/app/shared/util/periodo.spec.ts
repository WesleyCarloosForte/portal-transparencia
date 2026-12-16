import { descripcionPeriodo, maximoNumeroPeriodo, validarPeriodo } from './periodo';

describe('periodo', () => {
  it('acepta todos los datos vacios (NULL permitido)', () => {
    expect(validarPeriodo(null, null, null)).toBeNull();
    expect(validarPeriodo('anual', null, null)).toBeNull();
  });
  it('valida el rango por tipo', () => {
    expect(validarPeriodo('mensual', 2026, 13)).toContain('1 a 12');
    expect(validarPeriodo('trimestral', 2026, 5)).toContain('1 a 4');
    expect(validarPeriodo('semestral', 2026, 2)).toBeNull();
    expect(validarPeriodo('eventual', 2026, 40)).toBeNull();
  });
  it('rechaza anio o numero no enteros', () => {
    expect(validarPeriodo('mensual', 1.5, null)).not.toBeNull();
    expect(validarPeriodo('mensual', 2026, 0)).not.toBeNull();
  });
  it('maximo es null para anual y eventual', () => {
    expect(maximoNumeroPeriodo('anual')).toBeNull();
    expect(maximoNumeroPeriodo('mensual')).toBe(12);
  });
  it('describe sin inferir el anio', () => {
    expect(descripcionPeriodo('mensual', null, 3)).toBe('marzo de año no informado');
    expect(descripcionPeriodo('mensual', 2026, 3)).toBe('marzo de 2026');
    expect(descripcionPeriodo(null, null, null)).toBe('Período no informado');
  });
});
