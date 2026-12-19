import { nombreFila } from './nombre-fila';

describe('nombreFila', () => {
  it('acorta el prefijo repetido y el año del bloque', () => {
    expect(nombreFila('Nóminas – Enero 2026', 'Nóminas', 2026)).toBe('Enero');
    expect(nombreFila('Transparencia – Ley N° 5189/2014 – Informe 2025', 'Ley N° 5189/2014', 2025)).toBe('Informe');
  });
  it('sin sección, con otra categoría o sin separador deja el título completo', () => {
    expect(nombreFila('Nóminas – Enero 2026', null, 2026)).toBe('Nóminas – Enero 2026');
    expect(nombreFila('Nóminas – Enero 2026', 'Presupuesto', 2026)).toBe('Nóminas – Enero 2026');
    expect(nombreFila('Enero 2026', 'Nóminas', 2026)).toBe('Enero 2026');
  });
  it('si no queda nada o el año es otro, conserva lo que entienda mejor', () => {
    expect(nombreFila('Nóminas – 2026', 'Nóminas', 2026)).toBe('Nóminas – 2026');
    expect(nombreFila('Nóminas – Enero 2025', 'Nóminas', 2026)).toBe('Enero 2025');
  });
});
