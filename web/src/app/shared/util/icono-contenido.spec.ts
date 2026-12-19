import { iconoDeContenido } from './icono-contenido';

describe('iconoDeContenido', () => {
  it('usa la clave, luego la categoría y al final uno genérico', () => {
    expect(iconoDeContenido('servicio-patente-comercial', 'Tributos')).toBe('comercio');
    expect(iconoDeContenido('servicio-nuevo', 'Obras')).toBe('obras');
    expect(iconoDeContenido('servicio-otro', null)).toBe('generico');
    expect(iconoDeContenido('servicio-otro', 'Salud')).toBe('generico');
  });
});
