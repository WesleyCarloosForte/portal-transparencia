import { esVideo } from './es-video';

describe('esVideo', () => {
  it('solo mp4', () => {
    expect(esVideo({ tipoValidado: 'mp4' })).toBe(true);
    expect(esVideo({ tipoValidado: 'MP4' })).toBe(true);
    expect(esVideo({ tipoValidado: 'pdf' })).toBe(false);
    expect(esVideo({ tipoValidado: 'jpeg' })).toBe(false);
  });
});
