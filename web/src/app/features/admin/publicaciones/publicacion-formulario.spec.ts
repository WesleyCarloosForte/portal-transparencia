import { construirRequest, ValoresFormularioPublicacion } from './publicacion-formulario';

const base: ValoresFormularioPublicacion = {
  titulo: '  Nómina de prueba  ',
  resumen: '',
  referencia: ' ',
  procedencia: 'Área de prueba',
  tipoDocumento: '',
  dependencia: '',
  fechaDocumento: '2026-01-31',
  tipoPeriodo: '',
  anioPeriodo: '',
  numeroPeriodo: null,
  modulosIds: ['m-1'],
  archivos: [
    { archivoId: 'a-1', orden: 9, etiqueta: ' ' },
    { archivoId: 'a-2', orden: 3, etiqueta: 'Anexo' },
  ],
};

describe('construirRequest', () => {
  it('vacios van como NULL y no se infiere el anio de la fecha', () => {
    const r = construirRequest(base, 7);
    expect(r.titulo).toBe('Nómina de prueba');
    expect(r.resumen).toBeNull();
    expect(r.referencia).toBeNull();
    expect(r.anioPeriodo).toBeNull();
    expect(r.numeroPeriodo).toBeNull();
    expect(r.tipoPeriodo).toBeNull();
    expect(r.fechaDocumento).toBe('2026-01-31');
  });
  it('versionEsperada es el token recibido y es null al crear', () => {
    expect(construirRequest(base, 7).versionEsperada).toBe(7);
    expect(construirRequest(base, null).versionEsperada).toBeNull();
  });
  it('reasigna el orden segun la posicion', () => {
    const r = construirRequest(base, null);
    expect(r.archivos).toEqual([
      { archivoId: 'a-1', orden: 1, etiqueta: null },
      { archivoId: 'a-2', orden: 2, etiqueta: 'Anexo' },
    ]);
  });
  it('convierte periodo numerico en texto a entero', () => {
    const r = construirRequest({ ...base, anioPeriodo: '2026', numeroPeriodo: '3', tipoPeriodo: 'mensual' }, null);
    expect(r.anioPeriodo).toBe(2026);
    expect(r.numeroPeriodo).toBe(3);
  });
});
