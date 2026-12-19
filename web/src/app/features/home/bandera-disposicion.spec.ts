import { disposicionTableta, disposicionTelefono, EXTENSION_VERTICAL_MOVIL, EXTENSION_VERTICAL_TABLETA, SEPARACION_TITULO } from './bandera-disposicion';
import { ALTO_TELA, TelaSimulacion } from './tela-simulacion';

describe('disposicionTelefono', () => {
  it('la malla móvil no baja más de lo supuesto (EXTENSION_VERTICAL_MOVIL) en 120 s simulados', () => {
    const t = new TelaSimulacion({ columnas: 32, filas: 18, iteraciones: 6, semilla: 7 });
    t.simular(4);
    let ext = 0;
    for (let s = 0; s < 7200; s++) {
      t.paso();
      if (s % 4) continue;
      t.aplicarOnda();
      let mn = 9;
      for (let p = 0; p < t.total; p++) mn = Math.min(mn, t.posOnda[p * 3 + 1]);
      ext = Math.max(ext, ALTO_TELA / 2 - mn);
    }
    expect(ext).toBeLessThanOrEqual(EXTENSION_VERTICAL_MOVIL);
  });

  it('deja >= 24 px entre la esquina más baja y el título en 320-639 px de ancho', () => {
    for (const banda of [232, 248, 260]) {
      for (let ancho = 320; ancho < 640; ancho += 5) {
        const d = disposicionTelefono(ancho, banda);
        const masBajo = d.panoSuperior + EXTENSION_VERTICAL_MOVIL * d.panoAncho;
        expect(masBajo).toBeLessThanOrEqual(banda - SEPARACION_TITULO + 0.001);
        expect(d.mastilX + 1.02 * d.panoAncho).toBeLessThanOrEqual(ancho - 20);
        expect(d.panoAncho / ancho).toBeLessThanOrEqual(0.56);
      }
    }
  });

  it('tableta: paño ~40% del ancho, a la derecha y a >= 24 px del título', () => {
    for (let ancho = 640; ancho < 960; ancho += 20) {
      const d = disposicionTableta(ancho, 416);
      expect(d.panoAncho / ancho).toBeLessThanOrEqual(0.4 + 1e-9);
      expect(d.panoSuperior + EXTENSION_VERTICAL_TABLETA * d.panoAncho).toBeLessThanOrEqual(416 - SEPARACION_TITULO + 0.001);
      expect(d.mastilX + 1.02 * d.panoAncho).toBeLessThanOrEqual(ancho);
    }
  });
});
