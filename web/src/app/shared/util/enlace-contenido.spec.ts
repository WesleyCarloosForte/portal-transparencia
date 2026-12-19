import { enlaceContenido } from './enlace-contenido';

describe('enlaceContenido', () => {
  it('acepta rutas internas y https', () => {
    expect(enlaceContenido('/transparencia')).toEqual({ interno: true, destino: '/transparencia' });
    expect(enlaceContenido('https://ejemplo.gov.py/x')?.interno).toBe(false);
  });

  it('descarta lo demás', () => {
    for (const v of ['javascript:alert(1)', 'http://ejemplo.com', '//otro.com', '/\\otro', 'texto', '', null, undefined]) {
      expect(enlaceContenido(v)).toBeNull();
    }
  });
});
