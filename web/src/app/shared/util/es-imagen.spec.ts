import { esImagen } from './es-imagen';

describe('esImagen', () => {
  it('png, jpeg y svg son imagen; pdf, csv y otros no', () => {
    expect(['png', 'jpeg', 'svg', 'JPEG'].map((t) => esImagen({ tipoValidado: t }))).toEqual([true, true, true, true]);
    expect(['pdf', 'csv', 'mp4', 'pptx', ''].map((t) => esImagen({ tipoValidado: t }))).toEqual([false, false, false, false, false]);
  });
});
