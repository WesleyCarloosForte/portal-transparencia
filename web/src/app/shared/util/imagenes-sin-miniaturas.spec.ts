import { ArchivoPublico } from '../models/archivo-publico';
import { imagenesSinMiniaturas } from './imagenes-sin-miniaturas';

const f = (nombre: string, tipo = 'jpeg'): ArchivoPublico => ({ archivoId: nombre, orden: 1, etiqueta: null, nombre, tipoValidado: tipo, tamanoBytes: 1, sha256: nombre });
const nombres = (l: ArchivoPublico[]) => l.map((x) => x.nombre);

describe('imagenesSinMiniaturas', () => {
  it('deja el original y quita las miniaturas aunque lleguen antes, conservando la primera aparición', () => {
    const r = imagenesSinMiniaturas([f('foto-250x175.jpg'), f('otra.jpg'), f('foto.jpg'), f('foto-1024x768.jpg')]);
    expect(nombres(r)).toEqual(['foto.jpg', 'otra.jpg']);
  });

  it('sin original: prefiere -scaled sobre una miniatura, jpg y jpeg cuentan como igual', () => {
    const r = imagenesSinMiniaturas([f('IMG-1024x768.jpeg'), f('IMG-scaled.jpeg'), f('IMG-300x200.jpg')]);
    expect(nombres(r)).toEqual(['IMG-scaled.jpeg']);
  });

  it('sin original ni scaled: la de mayor ancho por alto', () => {
    const r = imagenesSinMiniaturas([f('x-150x150.png', 'png'), f('x-1024x768.png', 'png'), f('x-300x225.png', 'png')]);
    expect(nombres(r)).toEqual(['x-1024x768.png']);
  });

  it('"...09.29.00.jpeg" y "...09.29.00-1.jpeg" son dos fotos', () => {
    const r = imagenesSinMiniaturas([f('WhatsApp Image 2024-05-01 at 09.29.00.jpeg'), f('WhatsApp Image 2024-05-01 at 09.29.00-1.jpeg')]);
    expect(r.length).toBe(2);
  });

  it('una miniatura sin hermana se conserva; extensiones distintas no se unen', () => {
    expect(nombres(imagenesSinMiniaturas([f('solo-250x175.jpg'), f('a.png', 'png'), f('a.jpg')]))).toEqual(['solo-250x175.jpg', 'a.png', 'a.jpg']);
  });

  it('no toca PDF, videos ni planillas aunque lleven sufijo, ni modifica la original', () => {
    const original = [f('acta-250x175.pdf', 'pdf'), f('acta.pdf', 'pdf'), f('foto.jpg'), f('foto-250x175.jpg')];
    const r = imagenesSinMiniaturas(original);
    expect(nombres(r)).toEqual(['acta-250x175.pdf', 'acta.pdf', 'foto.jpg']);
    expect(original.length).toBe(4);
  });
});
