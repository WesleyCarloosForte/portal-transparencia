import { correoValido, enlaceMapa, telefonoParaEnlace } from './datos-contacto';

describe('datos de contacto', () => {
  it('correo: solo con forma válida', () => {
    expect(correoValido(' a@b.com ')).toBe('a@b.com');
    expect(correoValido('sin arroba')).toBeNull();
    expect(correoValido('"x"@b.com')).toBeNull();
    expect(correoValido('')).toBeNull();
    expect(correoValido(null)).toBeNull();
  });

  it('teléfono: deja dígitos y "+" y rechaza lo raro', () => {
    expect(telefonoParaEnlace('+595 (21) 123-456')).toBe('+59521123456');
    expect(telefonoParaEnlace('021 123 456')).toBe('021123456');
    expect(telefonoParaEnlace('123')).toBeNull();
    expect(telefonoParaEnlace('llamar al 123456')).toBeNull();
    expect(telefonoParaEnlace('javascript:1')).toBeNull();
    expect(telefonoParaEnlace('')).toBeNull();
  });

  it('mapa: solo con dirección, codificada', () => {
    expect(enlaceMapa('')).toBeNull();
    expect(enlaceMapa('Calle A & B')).toBe('https://www.openstreetmap.org/search?query=Calle%20A%20%26%20B');
  });
});
