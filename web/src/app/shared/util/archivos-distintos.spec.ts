import { ArchivoPublico } from '../models/archivo-publico';
import { archivosDistintos } from './archivos-distintos';

const a = (id: string, sha: string): ArchivoPublico => ({ archivoId: id, orden: 1, etiqueta: null, nombre: `${id}.pdf`, tipoValidado: 'pdf', tamanoBytes: 1, sha256: sha });

describe('archivosDistintos', () => {
  it('muestra una sola vez los archivos con el mismo sha256 y no toca la lista original', () => {
    const original = [a('1', 'AA'), a('2', 'aa'), a('3', 'bb')];
    const r = archivosDistintos(original);
    expect(r.map((x) => x.archivoId)).toEqual(['1', '3']);
    expect(original.length).toBe(3);
  });

  it('sin huella no agrupa: cada archivo es distinto por su id', () => {
    expect(archivosDistintos([a('1', ''), a('2', '')]).length).toBe(2);
  });
});
