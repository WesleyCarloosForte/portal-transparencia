import { rafagaViento } from './viento';
/**
 * Simulación de tela en CPU (Verlet con restricciones), sin librerías. El borde izquierdo (columna 0) queda sujeto al mástil.
 * Coordenadas locales: x a la derecha (el ancho de la tela vale 1), y hacia arriba, z hacia el espectador. Alto = ALTO_TELA.
 * El viento empuja a la derecha y un poco hacia el espectador; la turbulencia en z nace en el mástil y viaja hacia el borde libre.
 */
export const ALTO_TELA = 660 / 1200;
export const PASO_FIJO = 1 / 60;

export interface OpcionesTela {
  columnas: number;
  filas: number;
  /** Iteraciones de las restricciones por paso. */
  iteraciones: number;
  /** Semilla del ruido del viento (la animación no se repite de forma perceptible). */
  semilla: number;
}

/** Parámetros físicos (unidades: ancho de la tela = 1, segundos). Exportado para poder ajustarlo en pruebas. */
export const AJUSTES = {
  gravedad: 0.45,
  vientoX: 1.15,
  vientoZ: 0.5,
  arrastreNormal: 0.55,
  arrastreTangente: 0.8,
  amortiguacion: 0.985,
  /** Resorte débil hacia el plano de la bandera: mantiene el centro (el emblema) mirando al espectador. */
  planoK: 12,
  turbulencia: 1.4,
  /** El paño se abomba suavemente hacia el espectador hacia el borde libre (z objetivo = abombado * u²). */
  abombado: 0.12,
  centroAncho: 0.5,
  pendienteMax: 0.3,
  planoBase: 0.12,
  fx: 1.0,
  fy: 0.7,
  flexion: 0.8,
  /** Ola viajera superpuesta (unidades: ancho = 1). Amplitud en y (silueta) y en z (relieve, solo hacia el borde libre). */
  ondaY: 0.03,
  ondaZ: 0.09,
  /** Contracción en x del borde libre (extensión 90-96 %) y caída por gravedad del extremo libre. */
  contraccion: 0.04,
  caida: 0.03,
};

const DOS_PI = Math.PI * 2;
const K1 = DOS_PI * 1.9;
const K2 = DOS_PI * 3.1;

function paso01(a: number, b: number, x: number): number {
  const t = Math.min(1, Math.max(0, (x - a) / (b - a)));
  return t * t * (3 - 2 * t);
}

function hash(i: number, j: number, k: number, s: number): number {
  let h = (Math.imul(i, 374761393) + Math.imul(j, 668265263) + Math.imul(k, 2147483647) + Math.imul(s, 1274126177)) | 0;
  h = Math.imul(h ^ (h >>> 13), 1274126177);
  h ^= h >>> 16;
  return ((h >>> 0) / 4294967295) * 2 - 1;
}

function suave(t: number): number {
  return t * t * (3 - 2 * t);
}

/** Ruido de valor 3D suave, en [-1, 1]. */
export function ruido3(x: number, y: number, z: number, s: number): number {
  const xi = Math.floor(x), yi = Math.floor(y), zi = Math.floor(z);
  const fx = suave(x - xi), fy = suave(y - yi), fz = suave(z - zi);
  const l = (a: number, b: number, t: number) => a + (b - a) * t;
  const c = (dx: number, dy: number, dz: number) => hash(xi + dx, yi + dy, zi + dz, s);
  return l(
    l(l(c(0, 0, 0), c(1, 0, 0), fx), l(c(0, 1, 0), c(1, 1, 0), fx), fy),
    l(l(c(0, 0, 1), c(1, 0, 1), fx), l(c(0, 1, 1), c(1, 1, 1), fx), fy),
    fz,
  );
}

interface Restriccion { a: number; b: number; largo: number; k: number }

const raiz = Math.sqrt;

export class TelaSimulacion {
  readonly columnas: number;
  readonly filas: number;
  readonly total: number;
  /** Posiciones actuales (x, y, z por partícula). */
  readonly pos: Float64Array;
  readonly previa: Float64Array;
  readonly reposo: Float64Array;
  tiempo = 0;
  /** Posiciones con la ola viajera y el movimiento de los nudos aplicados (lo que se dibuja y se mide). */
  readonly posOnda: Float64Array;
  private fase1 = 0;
  private fase2 = 0;
  private readonly normales: Float64Array;
  private readonly restricciones: Restriccion[] = [];
  private ra = new Int32Array(0);
  private rb = new Int32Array(0);
  private rl = new Float64Array(0);
  private rk = new Float64Array(0);
  private rca = new Float64Array(0);
  private rcb = new Float64Array(0);
  private readonly iteraciones: number;
  private readonly semilla: number;
  private acumulado = 0;

  constructor(opciones: OpcionesTela) {
    this.columnas = opciones.columnas;
    this.filas = opciones.filas;
    this.total = opciones.columnas * opciones.filas;
    this.iteraciones = opciones.iteraciones;
    this.semilla = opciones.semilla;
    this.pos = new Float64Array(this.total * 3);
    this.posOnda = new Float64Array(this.total * 3);
    this.previa = new Float64Array(this.total * 3);
    this.reposo = new Float64Array(this.total * 3);
    this.normales = new Float64Array(this.total * 3);
    const dx = 1 / (this.columnas - 1);
    const dy = ALTO_TELA / (this.filas - 1);
    for (let j = 0; j < this.filas; j++) {
      for (let i = 0; i < this.columnas; i++) {
        const p = (j * this.columnas + i) * 3;
        this.reposo[p] = i * dx;
        this.reposo[p + 1] = ALTO_TELA / 2 - j * dy;
        this.reposo[p + 2] = 0;
      }
    }
    this.pos.set(this.reposo);
    this.previa.set(this.reposo);
    this.armarRestricciones();
  }

  private id(i: number, j: number): number {
    return j * this.columnas + i;
  }

  private agregar(a: number, b: number, k: number): void {
    const largo = Math.hypot(
      this.reposo[a * 3] - this.reposo[b * 3],
      this.reposo[a * 3 + 1] - this.reposo[b * 3 + 1],
      this.reposo[a * 3 + 2] - this.reposo[b * 3 + 2],
    );
    this.restricciones.push({ a, b, largo, k });
  }

  private armarRestricciones(): void {
    for (let j = 0; j < this.filas; j++) {
      for (let i = 0; i < this.columnas; i++) {
        const a = this.id(i, j);
        if (i + 1 < this.columnas) this.agregar(a, this.id(i + 1, j), 1);
        if (j + 1 < this.filas) this.agregar(a, this.id(i, j + 1), 1);
        if (i + 1 < this.columnas && j + 1 < this.filas) {
          this.agregar(a, this.id(i + 1, j + 1), 0.6);
          this.agregar(this.id(i + 1, j), this.id(i, j + 1), 0.6);
        }
        if (i + 2 < this.columnas) this.agregar(a, this.id(i + 2, j), AJUSTES.flexion);
        if (j + 2 < this.filas) this.agregar(a, this.id(i, j + 2), AJUSTES.flexion);
      }
    }
    const n = this.restricciones.length;
    this.ra = new Int32Array(n); this.rb = new Int32Array(n); this.rl = new Float64Array(n); this.rk = new Float64Array(n);
    this.rca = new Float64Array(n); this.rcb = new Float64Array(n);
    this.restricciones.forEach((r, q) => {
      this.ra[q] = r.a * 3; this.rb[q] = r.b * 3; this.rl[q] = r.largo; this.rk[q] = r.k;
      const fa = r.a % this.columnas === 0, fb = r.b % this.columnas === 0;
      this.rca[q] = fa ? 0 : fb ? 1 : 0.5; this.rcb[q] = fb ? 0 : fa ? 1 : 0.5;
    });
  }

  /** Avanza el tiempo real con paso fijo. Un salto largo (pestaña oculta) se recorta: nunca más de 6 pasos. */
  avanzar(dt: number): void {
    this.acumulado += Math.min(Math.max(dt, 0), 0.1);
    let pasos = 0;
    while (this.acumulado >= PASO_FIJO && pasos < 6) {
      this.paso();
      this.acumulado -= PASO_FIJO;
      pasos++;
    }
    if (pasos === 6) this.acumulado = 0;
  }

  /** Simula `segundos` de golpe (precalentado y pruebas). */
  simular(segundos: number): void {
    const n = Math.round(segundos / PASO_FIJO);
    for (let k = 0; k < n; k++) this.paso();
  }

  /** Multiplicador lento de las ráfagas: tensa y afloja de a poco, sin período fijo. */
  rafaga(t: number): number {
    return rafagaViento(t, this.semilla);
  }

  /** Desplazamiento x (unidades de ancho) del borde sujeto: nudos que ceden con las ráfagas y vaina que se curva entre ambos. */
  bordeX(v: number, t: number): number {
    const s = this.semilla;
    const g = this.rafaga(t);
    const nudo = (k: number) => 0.0035 * Math.max(0, 0.55 + 0.6 * (g - 1) + 0.35 * ruido3(t * 0.37, k, 2, s));
    const arriba = nudo(1.3), abajo = nudo(4.7);
    const comba = 0.0035 * Math.max(0, 0.5 + 0.5 * (g - 1) + 0.3 * ruido3(t * 0.29, 8.2, 3, s));
    return arriba + (abajo - arriba) * v + comba * Math.sin(Math.PI * v);
  }

  /** Aplica la ola viajera y el movimiento de los nudos sobre `pos`, dejando el resultado en `posOnda`. */
  aplicarOnda(): void {
    const { pos, posOnda, columnas, filas, reposo } = this;
    const t = this.tiempo, s = this.semilla;
    const amp = 1 + 0.25 * ruido3(t * 0.17, 2.2, 0, s) + 0.12 * ruido3(t * 0.53, 7, 1, s + 3);
    const lenta = Math.sin(this.fase1 * 0.8);
    for (let j = 0; j < filas; j++) {
      const v = j / (filas - 1);
      const borde = this.bordeX(v, t);
      for (let i = 0; i < columnas; i++) {
        const p = (j * columnas + i) * 3;
        const u = reposo[p];
        const env = Math.pow(u, 1.2);
        const a1 = K1 * u - this.fase1 + 0.9 * v;
        const a2 = K2 * u - this.fase2 - 1.3 * v + 1.1;
        const w = 0.7 * Math.sin(a1) + 0.3 * Math.sin(a2);
        const envZ = paso01(0.62, 0.97, u);
        const falda = 1 - paso01(0, 0.1, u);
        posOnda[p] = pos[p] - u * (AJUSTES.contraccion + 0.03 * lenta) * (0.4 + 0.6 * u) + borde * falda;
        posOnda[p + 1] = pos[p + 1] + AJUSTES.ondaY * amp * env * w - AJUSTES.caida * u * u;
        posOnda[p + 2] = pos[p + 2] + AJUSTES.ondaZ * amp * envZ * Math.cos(a1);
      }
    }
  }

  paso(): void {
    const h = PASO_FIJO;
    const t = this.tiempo;
    this.fase1 += h * DOS_PI * 0.28 * (1 + 0.4 * ruido3(t * 0.11, 5.5, 4, this.semilla));
    this.fase2 += h * DOS_PI * 0.2 * (1 + 0.5 * ruido3(t * 0.09, 1.7, 5, this.semilla + 2));
    const { pos, previa, normales, columnas, filas } = this;
    this.calcularNormales();
    const gust = this.rafaga(t);
    this.actualizarViento(t);
    for (let j = 0; j < filas; j++) {
      for (let i = 1; i < columnas; i++) {
        const p = (j * columnas + i) * 3;
        const x = pos[p], y = pos[p + 1], z = pos[p + 2];
        const vx = (x - previa[p]) / h, vy = (y - previa[p + 1]) / h, vz = (z - previa[p + 2]) / h;
        // El viento viaja: la turbulencia en z nace en el mástil y avanza hacia el borde libre (ruido por columna y fila, ver `viento`).
        const wx = this.vientoX[i] * gust;
        const wz = (AJUSTES.vientoZ + AJUSTES.turbulencia * this.turb[j * columnas + i]) * gust;
        const rx = wx - vx, ry = -vy, rz = wz - vz;
        const nx = normales[p], ny = normales[p + 1], nz = normales[p + 2];
        const vn = rx * nx + ry * ny + rz * nz;
        const ax = AJUSTES.arrastreNormal * vn * nx + AJUSTES.arrastreTangente * (rx - vn * nx);
        const ay = -AJUSTES.gravedad + AJUSTES.arrastreNormal * vn * ny + AJUSTES.arrastreTangente * (ry - vn * ny);
        // Resorte al plano, más fuerte en la zona central (donde está el emblema) y casi nulo en el borde libre.
        const u = this.reposo[p];
        const centro = Math.max(0, 1 - Math.abs(u - 0.5) / AJUSTES.centroAncho);
        const az = AJUSTES.arrastreNormal * vn * nz + AJUSTES.arrastreTangente * (rz - vn * nz) - AJUSTES.planoK * (AJUSTES.planoBase + centro) * (z - AJUSTES.abombado * u * u);
        pos[p] = x + (x - previa[p]) * AJUSTES.amortiguacion + ax * h * h;
        pos[p + 1] = y + (y - previa[p + 1]) * AJUSTES.amortiguacion + ay * h * h;
        pos[p + 2] = z + (z - previa[p + 2]) * AJUSTES.amortiguacion + az * h * h;
        previa[p] = x;
        previa[p + 1] = y;
        previa[p + 2] = z;
      }
    }
    this.fijarMastil();
    this.resolver();
    this.tiempo += h;
  }

  private vientoX = new Float64Array(0);
  private turb = new Float64Array(0);

  /** Ruido del viento por columna (x) y por celda (z). Se evalúa en una malla gruesa y se interpola, para no pagar ruido por partícula. */
  private actualizarViento(t: number): void {
    const { columnas, filas } = this;
    if (this.turb.length === 0) { this.turb = new Float64Array(this.total); this.vientoX = new Float64Array(columnas); }
    for (let i = 0; i < columnas; i++) {
      const x = this.reposo[i * 3];
      this.vientoX[i] = AJUSTES.vientoX * (1 + 0.12 * ruido3(x * 1.1 - t * 0.7, 0.4, t * 0.1, this.semilla + 9));
    }
    for (let j = 0; j < filas; j += 2) {
      for (let i = 0; i < columnas; i += 2) {
        const p = (j * columnas + i) * 3;
        this.turb[j * columnas + i] = ruido3(this.reposo[p] * AJUSTES.fx - t * 0.85, this.reposo[p + 1] * AJUSTES.fy, t * 0.12, this.semilla + 5);
      }
    }
    for (let j = 0; j < filas; j++) {
      for (let i = 0; i < columnas; i++) {
        if ((j & 1) === 0 && (i & 1) === 0) continue;
        const j0 = j & ~1, j1 = Math.min(j0 + 2, filas - 1 - ((filas - 1) & 1 ? 1 : 0)), i0 = i & ~1, i1 = Math.min(i0 + 2, columnas - 1 - ((columnas - 1) & 1 ? 1 : 0));
        const fj = j1 === j0 ? 0 : (j - j0) / (j1 - j0), fi = i1 === i0 ? 0 : (i - i0) / (i1 - i0);
        const T = this.turb, w = columnas;
        const a = T[j0 * w + i0], b = T[j0 * w + i1], c = T[j1 * w + i0], d = T[j1 * w + i1];
        this.turb[j * w + i] = (a * (1 - fi) + b * fi) * (1 - fj) + (c * (1 - fi) + d * fi) * fj;
      }
    }
  }

  private fijarMastil(): void {
    for (let j = 0; j < this.filas; j++) {
      const p = j * this.columnas * 3;
      for (let c = 0; c < 3; c++) { this.pos[p + c] = this.reposo[p + c]; this.previa[p + c] = this.reposo[p + c]; }
    }
  }

  private resolver(): void {
    const { pos, ra, rb, rl, rk, rca, rcb } = this;
    const n = ra.length;
    for (let it = 0; it < this.iteraciones; it++) {
      for (let q = 0; q < n; q++) {
        const a = ra[q], b = rb[q];
        const dx = pos[b] - pos[a], dy = pos[b + 1] - pos[a + 1], dz = pos[b + 2] - pos[a + 2];
        const d = raiz(dx * dx + dy * dy + dz * dz) || 1e-9;
        const f = ((d - rl[q]) / d) * rk[q];
        const ca = f * rca[q], cb = f * rcb[q];
        pos[a] += dx * ca; pos[a + 1] += dy * ca; pos[a + 2] += dz * ca;
        pos[b] -= dx * cb; pos[b + 1] -= dy * cb; pos[b + 2] -= dz * cb;
      }
    }
    this.limitarPendienteCentral();
    this.limitarEstiramiento();
    this.limitarPendienteCentral();
    this.limitarEstiramiento();
    this.fijarMastilSoloPos();
  }

  private fijarMastilSoloPos(): void {
    for (let j = 0; j < this.filas; j++) {
      const p = j * this.columnas * 3;
      for (let c = 0; c < 3; c++) this.pos[p + c] = this.reposo[p + c];
    }
  }

  /** En la zona central (u 0.3-0.7, donde está el emblema) la pendiente de z no pasa de ~20° en cada dirección. */
  private limitarPendienteCentral(): void {
    const { pos, columnas, filas } = this;
    const i0 = Math.floor(0.3 * (columnas - 1)), i1 = Math.ceil(0.7 * (columnas - 1));
    const m = AJUSTES.pendienteMax;
    for (let j = 0; j < filas; j++) {
      for (let i = i0; i <= i1; i++) {
        const a = (j * columnas + i - 1) * 3, b = a + 3;
        const lim = m * Math.max(Math.abs(pos[b] - pos[a]), 0.5 / (columnas - 1));
        const dz = pos[b + 2] - pos[a + 2];
        if (dz > lim) pos[b + 2] = pos[a + 2] + lim; else if (dz < -lim) pos[b + 2] = pos[a + 2] - lim;
      }
    }
    for (let i = i0; i <= i1; i++) {
      for (let j = 1; j < filas; j++) {
        const a = ((j - 1) * columnas + i) * 3, b = (j * columnas + i) * 3;
        const lim = m * Math.max(Math.abs(pos[b + 1] - pos[a + 1]), 0.5 * ALTO_TELA / (filas - 1));
        const dz = pos[b + 2] - pos[a + 2];
        if (dz > lim) pos[b + 2] = pos[a + 2] + lim; else if (dz < -lim) pos[b + 2] = pos[a + 2] - lim;
      }
    }
  }

  /** Tope duro de alargamiento (3 %) de las aristas estructurales: recorre de la vaina hacia el borde libre. */
  private limitarEstiramiento(): void {
    const { pos, columnas, filas } = this;
    const dx = 1 / (columnas - 1) * 1.03;
    for (let j = 0; j < filas; j++) {
      for (let i = 1; i < columnas; i++) {
        const a = (j * columnas + i - 1) * 3, b = a + 3;
        const ex = pos[b] - pos[a], ey = pos[b + 1] - pos[a + 1], ez = pos[b + 2] - pos[a + 2];
        const d = raiz(ex * ex + ey * ey + ez * ez);
        if (d > dx) { const f = dx / d; pos[b] = pos[a] + ex * f; pos[b + 1] = pos[a + 1] + ey * f; pos[b + 2] = pos[a + 2] + ez * f; }
      }
    }
    const dy = (ALTO_TELA / (filas - 1)) * 1.03;
    for (let i = 1; i < columnas; i++) {
      for (let j = 1; j < filas; j++) {
        const a = ((j - 1) * columnas + i) * 3, b = (j * columnas + i) * 3;
        const ex = pos[b] - pos[a], ey = pos[b + 1] - pos[a + 1], ez = pos[b + 2] - pos[a + 2];
        const d = raiz(ex * ex + ey * ey + ez * ez);
        if (d > dy) { const f = dy / d; pos[b] = pos[a] + ex * f; pos[b + 1] = pos[a + 1] + ey * f; pos[b + 2] = pos[a + 2] + ez * f; }
      }
    }
  }


  /** Normales suaves por partícula (diferencias centrales sobre la malla). */
  calcularNormales(destino: Float64Array = this.normales, origen: Float64Array = this.pos, columnas = this.columnas, filas = this.filas): void {
    for (let j = 0; j < filas; j++) {
      for (let i = 0; i < columnas; i++) {
        const i0 = Math.max(i - 1, 0), i1 = Math.min(i + 1, columnas - 1);
        const j0 = Math.max(j - 1, 0), j1 = Math.min(j + 1, filas - 1);
        const a = (j * columnas + i0) * 3, b = (j * columnas + i1) * 3;
        const c = (j0 * columnas + i) * 3, d = (j1 * columnas + i) * 3;
        const ux = origen[b] - origen[a], uy = origen[b + 1] - origen[a + 1], uz = origen[b + 2] - origen[a + 2];
        // v apunta hacia abajo (j crece): la normal sale hacia el espectador cuando la tela está plana.
        const vx = origen[d] - origen[c], vy = origen[d + 1] - origen[c + 1], vz = origen[d + 2] - origen[c + 2];
        let nx = vy * uz - vz * uy, ny = vz * ux - vx * uz, nz = vx * uy - vy * ux;
        const l = Math.hypot(nx, ny, nz) || 1;
        nx /= l; ny /= l; nz /= l;
        const p = (j * columnas + i) * 3;
        destino[p] = nx; destino[p + 1] = ny; destino[p + 2] = nz;
      }
    }
  }

  /** Alargamiento máximo de las aristas estructurales respecto del reposo (0.03 = 3 %). */
  estiramientoMaximo(): number {
    let m = 0;
    for (const r of this.restricciones) {
      if (r.k !== 1) continue;
      const a = r.a * 3, b = r.b * 3;
      const d = Math.hypot(this.pos[b] - this.pos[a], this.pos[b + 1] - this.pos[a + 1], this.pos[b + 2] - this.pos[a + 2]);
      m = Math.max(m, d / r.largo - 1);
    }
    return m;
  }

  /** Cuánto del ancho llega a extenderse el borde libre en x (1 = totalmente extendida). */
  extension(): number {
    let s = 0;
    for (let j = 0; j < this.filas; j++) s += this.pos[(j * this.columnas + this.columnas - 1) * 3];
    return s / this.filas;
  }

  esFinita(): boolean {
    for (let k = 0; k < this.pos.length; k++) if (!Number.isFinite(this.pos[k])) return false;
    return true;
  }
}
