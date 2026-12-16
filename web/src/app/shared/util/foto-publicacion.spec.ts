import { ArchivoPublico } from '../models/archivo-publico';
import { primeraFoto } from './foto-publicacion';

const a = (orden: number, tipo: string, id = `a${orden}`): ArchivoPublico => ({ archivoId: id, orden, etiqueta: null, nombre: id, tipoValidado: tipo, tamanoBytes: 1, sha256: 'x' });

describe('primeraFoto', () => {
  it('elige la primera imagen por orden, saltando documentos', () => {
    expect(primeraFoto([a(3, 'jpeg'), a(1, 'pdf'), a(2, 'png')])?.archivoId).toBe('a2');
  });
  it('sin imágenes devuelve null', () => {
    expect(primeraFoto([a(1, 'pdf')])).toBeNull();
    expect(primeraFoto(undefined)).toBeNull();
  });
});
