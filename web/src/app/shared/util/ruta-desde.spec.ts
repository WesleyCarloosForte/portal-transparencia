import { rutaDesdeSegura } from './ruta-desde';

describe('rutaDesdeSegura', () => {
  it('acepta rutas internas conocidas con sus filtros', () => {
    expect(rutaDesdeSegura('/nominas?anio=2026&q=sueldos')).toEqual({ ruta: '/nominas', queryParams: { anio: '2026', q: 'sueldos' } });
    expect(rutaDesdeSegura('/transparencia')).toEqual({ ruta: '/transparencia', queryParams: {} });
    expect(rutaDesdeSegura('/transparencia/rendicion-de-cuentas?pagina=2')?.ruta).toBe('/transparencia/rendicion-de-cuentas');
    expect(rutaDesdeSegura('/noticias?anio=2024')?.ruta).toBe('/noticias');
  });

  it.each([
    'https://malo.example/x',
    '//malo.example',
    '///malo.example',
    '/\\malo.example',
    'javascript:alert(1)',
    'nominas',
    '/admin/usuarios',
    '/transparencia/../admin',
    '/transparencia/a/b',
    '/nominas#x',
    '/nominas\n',
    '',
    null,
    undefined,
  ])('rechaza %s', (v) => {
    expect(rutaDesdeSegura(v as string | null | undefined)).toBeNull();
  });
});
