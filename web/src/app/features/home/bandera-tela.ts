import { crearTexturaSvg } from './bandera-texturas';
import { FRAGMENTO_MASTIL, FRAGMENTO_TELA, VERTICE_MASTIL, VERTICE_TELA } from './bandera-tela-shaders';
import { ALTO_TELA, TelaSimulacion } from './tela-simulacion';

const DISTANCIA = 6;
const FOV = (20 * Math.PI) / 180;
const SUBDIV = 2;
const PASOS_POR_TANDA = 40;
const PASOS_PRECALENTADO = 240;

/** Disposición en píxeles CSS, relativa al lienzo (origen arriba a la izquierda). */
export interface DisposicionBandera {
  /** Eje del mástil. */
  mastilX: number;
  /** Y del borde superior de la tela en el mástil. */
  panoSuperior: number;
  /** Ancho del paño (el alto sale de la proporción oficial 1200:660). */
  panoAncho: number;
  /** Grosor del mástil. */
  mastilAncho: number;
  /** Y donde el mástil empieza a fundirse con el carbón y Y donde desaparece. */
  fundidoIni: number;
  fundidoFin: number;
}

export interface OpcionesTela {
  movil: boolean;
  anchoTextura: number;
  urlAnverso: string;
  urlReverso: string;
}

type Mat4 = Float32Array;

function multiplicar(a: Mat4, b: Mat4): Mat4 {
  const r = new Float32Array(16);
  for (let c = 0; c < 4; c++) for (let f = 0; f < 4; f++) {
    let s = 0;
    for (let k = 0; k < 4; k++) s += a[k * 4 + f] * b[c * 4 + k];
    r[c * 4 + f] = s;
  }
  return r;
}

function traslacion(x: number, y: number, z: number): Mat4 {
  return new Float32Array([1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, x, y, z, 1]);
}

function escala(s: number): Mat4 {
  return new Float32Array([s, 0, 0, 0, 0, s, 0, 0, 0, 0, s, 0, 0, 0, 0, 1]);
}

function perspectiva(aspecto: number): Mat4 {
  const f = 1 / Math.tan(FOV / 2), n = 0.1, l = 40;
  return new Float32Array([f / aspecto, 0, 0, 0, 0, f, 0, 0, 0, 0, (l + n) / (n - l), -1, 0, 0, (2 * l * n) / (n - l), 0]);
}

function catmull(p0: number, p1: number, p2: number, p3: number, t: number): number {
  return 0.5 * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t * t * t);
}

/**
 * Bandera de tela en WebGL1 puro: la forma sale de una simulación en CPU (`TelaSimulacion`), el paño lleva las texturas
 * oficiales (anverso y reverso) y el mástil se dibuja con la misma perspectiva. No toca el DOM salvo el canvas recibido.
 */
export class BanderaTela {
  private readonly gl: WebGLRenderingContext;
  private readonly opciones: OpcionesTela;
  private readonly sim: TelaSimulacion;
  private readonly progTela: WebGLProgram;
  private readonly progMastil: WebGLProgram;
  private readonly bufDatos: WebGLBuffer;
  private readonly bufUv: WebGLBuffer;
  private readonly bufIndices: WebGLBuffer;
  private readonly bufMastil: WebGLBuffer;
  private readonly cantidadIndices: number;
  private readonly cols: number;
  private readonly filas: number;
  private readonly fino: Float64Array;
  private readonly normFino: Float64Array;
  private readonly datos: Float32Array;
  private readonly unif: Record<string, WebGLUniformLocation | null> = {};
  private texAnverso: WebGLTexture | null = null;
  private texReverso: WebGLTexture | null = null;
  private ancho = 1;
  private alto = 1;
  private dpr = 1;
  private disp: DisposicionBandera = { mastilX: 0, panoSuperior: 0, panoAncho: 100, mastilAncho: 8, fundidoIni: 0, fundidoFin: 1 };
  private pasosPrecalentados = 0;
  listo = false;

  /** Devuelve null si el navegador no ofrece WebGL o falla la compilación. */
  static crear(lienzo: HTMLCanvasElement, opciones: OpcionesTela): BanderaTela | null {
    try {
      const gl = lienzo.getContext('webgl', { alpha: true, premultipliedAlpha: true, antialias: true, depth: true }) as WebGLRenderingContext | null;
      return gl ? new BanderaTela(gl, opciones) : null;
    } catch {
      return null;
    }
  }

  private constructor(gl: WebGLRenderingContext, opciones: OpcionesTela) {
    this.gl = gl;
    this.opciones = opciones;
    this.sim = new TelaSimulacion(opciones.movil
      ? { columnas: 32, filas: 18, iteraciones: 6, semilla: 7 }
      : { columnas: 44, filas: 24, iteraciones: 8, semilla: 7 });
    this.progTela = this.enlazar(VERTICE_TELA, FRAGMENTO_TELA, ['a_pos', 'a_n', 'a_cur', 'a_uv']);
    this.progMastil = this.enlazar(VERTICE_MASTIL, FRAGMENTO_MASTIL, ['a_p', 'a_uv']);
    for (const n of ['u_vp', 'u_modelo', 'u_desvio', 'u_ojo', 'u_anverso', 'u_reverso']) this.unif[n] = gl.getUniformLocation(this.progTela, n);

    this.cols = (this.sim.columnas - 1) * SUBDIV + 1;
    this.filas = (this.sim.filas - 1) * SUBDIV + 1;
    const n = this.cols * this.filas;
    this.fino = new Float64Array(n * 3);
    this.normFino = new Float64Array(n * 3);
    this.datos = new Float32Array(n * 7);
    const uv = new Float32Array(n * 2);
    for (let j = 0; j < this.filas; j++) for (let i = 0; i < this.cols; i++) {
      uv[(j * this.cols + i) * 2] = i / (this.cols - 1);
      uv[(j * this.cols + i) * 2 + 1] = j / (this.filas - 1);
    }
    const idx = new Uint16Array((this.cols - 1) * (this.filas - 1) * 6);
    let q = 0;
    for (let j = 0; j < this.filas - 1; j++) for (let i = 0; i < this.cols - 1; i++) {
      const a = j * this.cols + i, b = a + 1, d = a + this.cols, e = d + 1;
      idx[q++] = a; idx[q++] = d; idx[q++] = b; idx[q++] = b; idx[q++] = d; idx[q++] = e;
    }
    this.cantidadIndices = idx.length;
    const crear = () => { const b = gl.createBuffer(); if (!b) throw new Error('buffer'); return b; };
    this.bufDatos = crear();
    this.bufUv = crear();
    this.bufIndices = crear();
    this.bufMastil = crear();
    gl.bindBuffer(gl.ARRAY_BUFFER, this.bufUv);
    gl.bufferData(gl.ARRAY_BUFFER, uv, gl.STATIC_DRAW);
    gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, this.bufIndices);
    gl.bufferData(gl.ELEMENT_ARRAY_BUFFER, idx, gl.STATIC_DRAW);
    gl.bindBuffer(gl.ARRAY_BUFFER, this.bufDatos);
    gl.bufferData(gl.ARRAY_BUFFER, this.datos.byteLength, gl.DYNAMIC_DRAW);
  }

  private enlazar(vs: string, fs: string, atributos: string[]): WebGLProgram {
    const gl = this.gl;
    const compilar = (tipo: number, fuente: string) => {
      const s = gl.createShader(tipo);
      if (!s) throw new Error('shader');
      gl.shaderSource(s, fuente);
      gl.compileShader(s);
      if (!gl.getShaderParameter(s, gl.COMPILE_STATUS)) throw new Error('compilación');
      return s;
    };
    const v = compilar(gl.VERTEX_SHADER, vs), f = compilar(gl.FRAGMENT_SHADER, fs);
    const p = gl.createProgram();
    if (!p) throw new Error('programa');
    gl.attachShader(p, v);
    gl.attachShader(p, f);
    atributos.forEach((a, i) => gl.bindAttribLocation(p, i, a));
    gl.linkProgram(p);
    gl.deleteShader(v);
    gl.deleteShader(f);
    if (!gl.getProgramParameter(p, gl.LINK_STATUS)) throw new Error('enlace');
    return p;
  }

  /** Rasteriza los dos SVG oficiales. Devuelve false si fallan (la bandera no se muestra). */
  async cargarTexturas(): Promise<boolean> {
    try {
      const [a, r] = await Promise.all([
        crearTexturaSvg(this.gl, this.opciones.urlAnverso, this.opciones.anchoTextura),
        crearTexturaSvg(this.gl, this.opciones.urlReverso, this.opciones.anchoTextura),
      ]);
      if (!a || !r) return false;
      this.texAnverso = a;
      this.texReverso = r;
      return true;
    } catch {
      return false;
    }
  }

  /** Simula una tanda del precalentado (~4 s en total, repartido entre cuadros). Devuelve true al terminar. */
  precalentar(): boolean {
    const n = Math.min(PASOS_POR_TANDA, PASOS_PRECALENTADO - this.pasosPrecalentados);
    for (let k = 0; k < n; k++) this.sim.paso();
    this.pasosPrecalentados += n;
    this.listo = this.pasosPrecalentados >= PASOS_PRECALENTADO;
    return this.listo;
  }

  /** Para movimiento reducido: precalienta todo de una vez y deja un cuadro estático bien plegado. */
  precalentarTodo(): void {
    while (!this.precalentar()) { /* tandas */ }
  }

  ajustar(ancho: number, alto: number, dpr: number, disp: DisposicionBandera): void {
    this.ancho = Math.max(1, ancho);
    this.alto = Math.max(1, alto);
    this.dpr = dpr;
    this.disp = disp;
    this.gl.viewport(0, 0, this.ancho, this.alto);
  }

  avanzar(dt: number): void {
    this.sim.avanzar(dt);
  }

  /** La simulación subyacente (para pruebas y mediciones). */
  get simulacion(): TelaSimulacion {
    return this.sim;
  }

  /** Malla fina: Catmull-Rom sobre la malla simulada, normales y curvatura (laplaciano de z) por vértice. */
  private actualizarMalla(): void {
    const s = this.sim, f = this.fino, nc = s.columnas, nf = s.filas;
    s.aplicarOnda();
    const pos = s.posOnda;
    const g = (i: number, j: number, c: number) => pos[(Math.min(Math.max(j, 0), nf - 1) * nc + Math.min(Math.max(i, 0), nc - 1)) * 3 + c];
    for (let jf = 0; jf < this.filas; jf++) {
      const j = Math.min(Math.floor(jf / SUBDIV), nf - 2), tj = jf / SUBDIV - j;
      for (let i2 = 0; i2 < this.cols; i2++) {
        const i = Math.min(Math.floor(i2 / SUBDIV), nc - 2), ti = i2 / SUBDIV - i;
        for (let c = 0; c < 3; c++) {
          const f0 = catmull(g(i - 1, j - 1, c), g(i, j - 1, c), g(i + 1, j - 1, c), g(i + 2, j - 1, c), ti);
          const f1 = catmull(g(i - 1, j, c), g(i, j, c), g(i + 1, j, c), g(i + 2, j, c), ti);
          const f2 = catmull(g(i - 1, j + 1, c), g(i, j + 1, c), g(i + 1, j + 1, c), g(i + 2, j + 1, c), ti);
          const f3 = catmull(g(i - 1, j + 2, c), g(i, j + 2, c), g(i + 1, j + 2, c), g(i + 2, j + 2, c), ti);
          f[(jf * this.cols + i2) * 3 + c] = catmull(f0, f1, f2, f3, tj);
        }
      }
    }
    s.calcularNormales(this.normFino, f, this.cols, this.filas);
    const d = this.datos;
    for (let jf = 0; jf < this.filas; jf++) {
      for (let i2 = 0; i2 < this.cols; i2++) {
        const p = jf * this.cols + i2;
        const zc = f[p * 3 + 2];
        const R = 3;
        const zl = f[(jf * this.cols + Math.max(i2 - R, 0)) * 3 + 2], zr = f[(jf * this.cols + Math.min(i2 + R, this.cols - 1)) * 3 + 2];
        const zu = f[(Math.max(jf - R, 0) * this.cols + i2) * 3 + 2], zd = f[(Math.min(jf + R, this.filas - 1) * this.cols + i2) * 3 + 2];
        const o = p * 7;
        d[o] = f[p * 3]; d[o + 1] = f[p * 3 + 1]; d[o + 2] = zc;
        d[o + 3] = this.normFino[p * 3]; d[o + 4] = this.normFino[p * 3 + 1]; d[o + 5] = this.normFino[p * 3 + 2];
        d[o + 6] = Math.max(0, (zl + zr + zu + zd) / 4 - zc);
      }
    }
    const gl = this.gl;
    gl.bindBuffer(gl.ARRAY_BUFFER, this.bufDatos);
    gl.bufferSubData(gl.ARRAY_BUFFER, 0, d);
  }

  dibujar(): void {
    const gl = this.gl;
    if (!this.listo || !this.texAnverso || !this.texReverso) return;
    this.actualizarMalla();

    const dpr = this.dpr;
    const aspecto = this.ancho / this.alto;
    const visAlto = 2 * Math.tan(FOV / 2) * DISTANCIA;
    const mundoPorPx = visAlto / (this.alto / dpr);
    const d = this.disp;
    const anchoMundo = d.panoAncho * mundoPorPx;
    const wx = (px: number) => (px - this.ancho / dpr / 2) * mundoPorPx;
    const wy = (py: number) => (this.alto / dpr / 2 - py) * mundoPorPx;
    // El origen local es el centro del borde sujeto: x a la derecha, y hacia arriba, z hacia el espectador.
    const centroY = d.panoSuperior + (ALTO_TELA * d.panoAncho) / 2;
    // La vaina queda a `separacion` px del asta (no pegada): la tela cuelga de la driza, no del mástil.
    const modelo = multiplicar(traslacion(wx(d.mastilX + this.separacion(d)), wy(centroY), 0), escala(anchoMundo));
    const vp = multiplicar(perspectiva(aspecto), traslacion(0, 0, -DISTANCIA));

    gl.clearColor(0, 0, 0, 0);
    gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
    gl.useProgram(this.progTela);
    gl.bindBuffer(gl.ARRAY_BUFFER, this.bufDatos);
    const paso = 7 * 4;
    gl.enableVertexAttribArray(0); gl.vertexAttribPointer(0, 3, gl.FLOAT, false, paso, 0);
    gl.enableVertexAttribArray(1); gl.vertexAttribPointer(1, 3, gl.FLOAT, false, paso, 12);
    gl.enableVertexAttribArray(2); gl.vertexAttribPointer(2, 1, gl.FLOAT, false, paso, 24);
    gl.bindBuffer(gl.ARRAY_BUFFER, this.bufUv);
    gl.enableVertexAttribArray(3); gl.vertexAttribPointer(3, 2, gl.FLOAT, false, 0, 0);
    gl.bindBuffer(gl.ELEMENT_ARRAY_BUFFER, this.bufIndices);
    gl.uniformMatrix4fv(this.unif['u_vp'], false, vp);
    gl.uniformMatrix4fv(this.unif['u_modelo'], false, modelo);
    gl.uniform3f(this.unif['u_ojo'], 0, 0, DISTANCIA);
    gl.activeTexture(gl.TEXTURE0); gl.bindTexture(gl.TEXTURE_2D, this.texAnverso); gl.uniform1i(this.unif['u_anverso'], 0);
    gl.activeTexture(gl.TEXTURE1); gl.bindTexture(gl.TEXTURE_2D, this.texReverso); gl.uniform1i(this.unif['u_reverso'], 1);
    gl.disable(gl.CULL_FACE);
    gl.enable(gl.BLEND);
    gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA);

    gl.enable(gl.DEPTH_TEST);
    gl.depthFunc(gl.LEQUAL);
    gl.uniform2f(this.unif['u_desvio'], 0, 0);
    gl.drawElements(gl.TRIANGLES, this.cantidadIndices, gl.UNSIGNED_SHORT, 0);
    gl.disableVertexAttribArray(2);
    gl.disableVertexAttribArray(3);

    this.dibujarMastil(d, dpr);
  }

  /** Distancia en px entre el eje del asta y el borde de la vaina: medio asta más el hueco por el que se ve el fondo. */
  private separacion(d: DisposicionBandera): number {
    return d.mastilAncho / 2 + (this.opciones.movil ? 4 : 8) * this.escalaAparejo(d);
  }

  /** El aparejo (ojales, nudos, roldana) se achica con el paño, con un mínimo legible. */
  private escalaAparejo(d: DisposicionBandera): number {
    return Math.min(1, Math.max(0.6, d.panoAncho / (this.opciones.movil ? 210 : 400)));
  }

  private dibujarMastil(d: DisposicionBandera, dpr: number): void {
    const k = this.escalaAparejo(d);
    const gl = this.gl;
    const movil = this.opciones.movil;
    const w = this.ancho / dpr, h = this.alto / dpr;
    const nx = (px: number) => (px / w) * 2 - 1;
    const ny = (py: number) => 1 - (py / h) * 2;
    const m = d.mastilAncho / 2;
    const t = this.sim.tiempo;
    const alto = ALTO_TELA * d.panoAncho;
    const arriba = d.panoSuperior - d.mastilAncho * 3.2;
    const fade = (y: number) => Math.min(1, Math.max(0, (y - d.fundidoIni) / Math.max(1, d.fundidoFin - d.fundidoIni)));
    const v: number[] = [];
    const quad = (x0: number, y0: number, x1: number, y1: number, qx0: number, qy0: number, qx1: number, qy1: number, tipo: number, f0: number, f1: number) => {
      const p = (x: number, y: number, qx: number, qy: number, f: number) => v.push(nx(x), ny(y), qx, qy, tipo, f);
      p(x0, y0, qx0, qy0, f0); p(x1, y0, qx1, qy0, f0); p(x0, y1, qx0, qy1, f1);
      p(x1, y0, qx1, qy0, f0); p(x1, y1, qx1, qy1, f1); p(x0, y1, qx0, qy1, f1);
    };
    const disco = (x: number, y: number, r: number, tipo: number) => quad(x - r, y - r, x + r, y + r, -1, -1, 1, 1, tipo, fade(y), fade(y));
    /** Cuerda como tira de cuadriláteros: el ancho va en v_q.x y el recorrido en px en v_q.y. */
    const cuerda = (pts: Array<[number, number]>, grosor: number) => {
      const gx = grosor * 0.5 + 0.7;
      let largo = 0;
      for (let i = 0; i + 1 < pts.length; i++) {
        const [xa, ya] = pts[i], [xb, yb] = pts[i + 1];
        const dx = xb - xa, dy = yb - ya, l = Math.hypot(dx, dy) || 1;
        const px = (-dy / l) * gx, py = (dx / l) * gx;
        const fa = fade(ya), fb = fade(yb);
        const p = (x: number, y: number, qx: number, qy: number, f: number) => v.push(nx(x), ny(y), qx, qy, 3, f);
        const k = gx / (grosor * 0.5 + 0.0001);
        p(xa - px, ya - py, -k, largo, fa); p(xa + px, ya + py, k, largo, fa); p(xb - px, yb - py, -k, largo + l, fb);
        p(xa + px, ya + py, k, largo, fa); p(xb + px, yb + py, k, largo + l, fb); p(xb - px, yb - py, -k, largo + l, fb);
        largo += l;
      }
    };

    // Asta: cuerpo en dos tramos (sólido y fundido con la base), remate y roldana.
    const x0 = d.mastilX - m, x1 = d.mastilX + m;
    quad(x0, arriba, x1, d.fundidoIni, -1, 0, 1, 0, 0, 0, 0);
    quad(x0, d.fundidoIni, x1, d.fundidoFin, -1, 0, 1, 0, 0, 0, 1);
    const r = m * 1.7;
    quad(d.mastilX - r, arriba - r * 1.6, d.mastilX + r, arriba + r * 0.4, -1, -1, 1, 1, 1, 0, 0);

    // Driza: baja desde la roldana, separada unos px del asta por la derecha, hasta la cornamusa.
    const gr = Math.max(1, (movil ? 1.25 : 2) * k);
    const xr = d.mastilX + m + (movil ? 2.2 : 3.5) * k;
    const yRoldana = arriba + r * 0.9;
    disco(xr - 0.5, yRoldana, (movil ? 2.2 : 3) * k, 2);
    // Ojales y nudos: salen del borde sujeto de la tela (los nudos ceden 1-3 px con las ráfagas).
    const fila = (vv: number) => {
      const bx = this.sim.bordeX(vv, t) * d.panoAncho;
      return { x: d.mastilX + this.separacion(d) + bx, y: d.panoSuperior + vv * alto, bx };
    };
    const oT = fila(0.035), oB = fila(0.965);
    const yCornamusa = movil ? 0 : Math.min(d.fundidoIni - 12, d.panoSuperior + alto + (d.fundidoIni - d.panoSuperior - alto) * 0.5);
    const finBajo = movil ? Math.min(d.fundidoFin, oB.y + 120) : yCornamusa;
    const tira = (ya: number, yb: number, tension: number): Array<[number, number]> => {
      const pts: Array<[number, number]> = [];
      const n = 10;
      for (let i = 0; i <= n; i++) {
        const s = i / n;
        const y = ya + (yb - ya) * s;
        pts.push([xr + tension * Math.sin(Math.PI * s), y]);
      }
      return pts;
    };
    // Tramo alto y tramo entre nudos, tensos (apenas siguen a los nudos); el de abajo, con comba leve que oscila.
    cuerda([[xr, yRoldana], [xr + oT.bx * 0.25, oT.y]], gr);
    cuerda(tira(oT.y, oB.y, 0.15 * (1 + Math.sin(t * 1.3))).map(([x, y], i, a) => [x + (oT.bx + (oB.bx - oT.bx) * (i / (a.length - 1))) * 0.25, y] as [number, number]), gr);
    const comba = (movil ? 0.9 : 1.6) * (1.0 + 0.55 * Math.sin(t * 0.9 + 1.2) + 0.35 * Math.sin(t * 1.7 + 0.4));
    cuerda(tira(oB.y, finBajo, comba), gr);
    // Lazos cortos que unen cada ojal con la driza, y nudos sobre ella.
    for (const o of [oT, oB]) {
      const yr = o.y + 0.5;
      cuerda([[o.x, o.y - 0.8], [(o.x + xr) / 2, o.y + 1.8], [xr, yr]], gr * 0.8);
      cuerda([[o.x, o.y + 0.8], [(o.x + xr) / 2, o.y - 1.4], [xr, yr - 0.4]], gr * 0.8);
      disco(xr, yr, (movil ? 1.6 : 2.3) * k, 4);
      disco(o.x, o.y, (movil ? 2.4 : 3.3) * k, 2);
    }
    // Cornamusa y vuelta de amarre (en teléfono la driza se funde con la base).
    if (!movil && yCornamusa > 0) {
      const cx = d.mastilX - m, cw = d.mastilAncho + 6;
      quad(cx - 1.5, yCornamusa + 5, cx + cw, yCornamusa + 9, 0, -1, 0, 1, 5, fade(yCornamusa), fade(yCornamusa));
      cuerda([[xr, yCornamusa], [d.mastilX - m * 0.4, yCornamusa + 4], [xr, yCornamusa + 8], [d.mastilX - m * 0.4, yCornamusa + 12]], gr);
    }

    gl.useProgram(this.progMastil);
    gl.disable(gl.DEPTH_TEST);
    gl.bindBuffer(gl.ARRAY_BUFFER, this.bufMastil);
    gl.bufferData(gl.ARRAY_BUFFER, new Float32Array(v), gl.STREAM_DRAW);
    const paso = 6 * 4;
    gl.enableVertexAttribArray(0); gl.vertexAttribPointer(0, 2, gl.FLOAT, false, paso, 0);
    gl.enableVertexAttribArray(1); gl.vertexAttribPointer(1, 2, gl.FLOAT, false, paso, 8);
    gl.enableVertexAttribArray(2); gl.vertexAttribPointer(2, 2, gl.FLOAT, false, paso, 16);
    gl.drawArrays(gl.TRIANGLES, 0, v.length / 6);
    gl.disableVertexAttribArray(1);
    gl.disableVertexAttribArray(2);
  }

  /** Libera programas, buffers y texturas; el contexto se suelta con la extensión cuando existe. */
  destruir(): void {
    const gl = this.gl;
    try {
      for (const b of [this.bufDatos, this.bufUv, this.bufIndices, this.bufMastil]) gl.deleteBuffer(b);
      gl.deleteProgram(this.progTela);
      gl.deleteProgram(this.progMastil);
      if (this.texAnverso) gl.deleteTexture(this.texAnverso);
      if (this.texReverso) gl.deleteTexture(this.texReverso);
      gl.getExtension('WEBGL_lose_context')?.loseContext();
    } catch {
      /* el contexto ya se perdió */
    }
  }
}
