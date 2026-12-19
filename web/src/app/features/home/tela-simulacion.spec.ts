import { ALTO_TELA, PASO_FIJO, TelaSimulacion } from './tela-simulacion';

function nueva(columnas = 44, filas = 24, iteraciones = 8): TelaSimulacion {
  return new TelaSimulacion({ columnas, filas, iteraciones, semilla: 7 });
}

describe('TelaSimulacion', () => {
  it('el borde sujeto al mástil no se mueve', () => {
    const t = nueva();
    t.simular(6);
    for (let j = 0; j < t.filas; j++) {
      const p = j * t.columnas * 3;
      for (let c = 0; c < 3; c++) expect(t.pos[p + c]).toBe(t.reposo[p + c]);
    }
  });

  it('no produce NaN tras 10 s simulados ni tras un salto de tiempo (pestaña oculta)', () => {
    const t = nueva();
    t.simular(10);
    expect(t.esFinita()).toBe(true);
    const antes = t.tiempo;
    t.avanzar(3600); // una hora oculta
    expect(t.esFinita()).toBe(true);
    expect(t.tiempo - antes).toBeLessThanOrEqual(6 * PASO_FIJO + 1e-9);
    t.avanzar(-5);
    expect(t.esFinita()).toBe(true);
  });

  it('en 60 s: estiramiento < 5 %, paño extendido y el emblema central siempre de frente y casi redondo', () => {
    const t = nueva();
    t.simular(4);
    const normales = new Float64Array(t.total * 3);
    const R = 83.7 / 1200;
    let estiramiento = 0, extMin = 9, anguloMax = 0, dorsos = 0, razonMin = 9;
    const punto = (u: number, v: number): number[] => {
      const fi = u * (t.columnas - 1), fj = (v / ALTO_TELA) * (t.filas - 1);
      const i0 = Math.min(t.columnas - 2, Math.floor(fi)), j0 = Math.min(t.filas - 2, Math.floor(fj));
      const a = fi - i0, b = fj - j0;
      const g = (i: number, j: number, c: number) => t.posOnda[(j * t.columnas + i) * 3 + c];
      return [0, 1, 2].map((c) => (1 - a) * (1 - b) * g(i0, j0, c) + a * (1 - b) * g(i0 + 1, j0, c) + (1 - a) * b * g(i0, j0 + 1, c) + a * b * g(i0 + 1, j0 + 1, c));
    };
    for (let s = 0; s < 3600; s++) {
      t.paso();
      if (s % 6) continue;
      estiramiento = Math.max(estiramiento, t.estiramientoMaximo());
      extMin = Math.min(extMin, t.extension());
      t.aplicarOnda();
      t.calcularNormales(normales, t.posOnda);
      for (let j = 0; j < t.filas; j++) {
        for (let i = 0; i < t.columnas; i++) {
          const u = i / (t.columnas - 1);
          if (u < 0.35 || u > 0.65) continue;
          const nz = normales[(j * t.columnas + i) * 3 + 2];
          if (nz < 0) dorsos++;
          anguloMax = Math.max(anguloMax, (Math.acos(Math.min(1, Math.max(-1, nz))) * 180) / Math.PI);
        }
      }
      let x0 = 9, x1 = -9, y0 = 9, y1 = -9;
      for (let k = 0; k < 24; k++) {
        const ang = (k / 24) * Math.PI * 2;
        const p = punto(0.5 + R * Math.cos(ang), ALTO_TELA / 2 + R * Math.sin(ang));
        x0 = Math.min(x0, p[0]); x1 = Math.max(x1, p[0]); y0 = Math.min(y0, p[1]); y1 = Math.max(y1, p[1]);
      }
      razonMin = Math.min(razonMin, (x1 - x0) / (y1 - y0));
    }
    expect(t.esFinita()).toBe(true);
    expect(estiramiento).toBeLessThan(0.05);
    expect(extMin).toBeGreaterThan(0.75);
    expect(anguloMax).toBeLessThanOrEqual(35);
    expect(dorsos).toBe(0);
    expect(razonMin).toBeGreaterThanOrEqual(0.8);
  });

  it('el borde sujeto queda paralelo al asta (x y z constantes, nudos que ceden <= 4 px) durante 60 s', () => {
    const t = nueva();
    t.simular(4);
    const ANCHO_PX = 480;
    let maxX = 0, minX = 9, maxZ = 0, maxY = 0;
    for (let s = 0; s < 3600; s++) {
      t.paso();
      if (s % 6) continue;
      t.aplicarOnda();
      for (let j = 0; j < t.filas; j++) {
        const p = j * t.columnas * 3;
        const dx = (t.posOnda[p] - t.reposo[p]) * ANCHO_PX;
        maxX = Math.max(maxX, dx); minX = Math.min(minX, dx);
        maxZ = Math.max(maxZ, Math.abs(t.posOnda[p + 2]));
        maxY = Math.max(maxY, Math.abs(t.posOnda[p + 1] - t.reposo[p + 1]));
      }
    }
    // Con z constante la proyección en perspectiva no inclina el borde: la x en pantalla solo varía por los nudos.
    expect(maxZ).toBe(0);
    expect(maxY).toBe(0);
    expect(minX).toBeGreaterThanOrEqual(0);
    expect(maxX).toBeLessThanOrEqual(4);
  });

  it('la silueta ondula (alto de ola visible) y la extensión del paño queda entre 80 y 100 %', () => {
    const t = nueva();
    t.simular(4);
    let ondaMax = 0, extMin = 9;
    for (let s = 0; s < 1800; s++) {
      t.paso();
      if (s % 6) continue;
      t.aplicarOnda();
      let mn = 9, mx = -9, ext = 0;
      for (let i = Math.floor(t.columnas * 0.5); i < t.columnas; i++) {
        const d = t.posOnda[i * 3 + 1] - t.reposo[i * 3 + 1];
        mn = Math.min(mn, d); mx = Math.max(mx, d);
      }
      for (let j = 0; j < t.filas; j++) ext += t.posOnda[(j * t.columnas + t.columnas - 1) * 3];
      ondaMax = Math.max(ondaMax, (mx - mn) / ALTO_TELA);
      extMin = Math.min(extMin, ext / t.filas);
    }
    expect(ondaMax).toBeGreaterThan(0.06);
    expect(extMin).toBeGreaterThan(0.8);
  });

  it('la malla de teléfono (32x18) cumple lo mismo', () => {
    const t = nueva(32, 18, 6);
    t.simular(20);
    expect(t.esFinita()).toBe(true);
    expect(t.estiramientoMaximo()).toBeLessThan(0.05);
    expect(t.extension()).toBeGreaterThan(0.85);
  });
});
