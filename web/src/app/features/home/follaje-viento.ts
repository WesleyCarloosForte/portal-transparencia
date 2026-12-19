import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, NgZone, afterNextRender, inject, viewChild } from '@angular/core';
import { FOLLAJE_FRAGMENTO, FOLLAJE_VERTICE } from './follaje-shaders';
import { esperarFotoYOcio } from './portada-foto';
import { Animable, PortadaMovimiento } from './portada-movimiento';
import { rafagaViento } from './viento';

const MASCARA_ESCRITORIO = '/imagenes/follaje-mascara-escritorio-ea40ddea.webp';
const MASCARA_MOVIL = '/imagenes/follaje-mascara-movil-52221223.webp';

/**
 * Viento en el follaje de la foto de portada. Un lienzo WebGL propio, entre la foto y la gradación, que dibuja SOLO el follaje
 * desplazado: muestrea la misma imagen que ya descargó el navegador (sin segunda descarga) y una máscara alineada en grises.
 * No tiñe, ilumina ni agrega nada: el color de cada píxel es el de la foto. Sin WebGL, con movimiento reducido o si el equipo no
 * da abasto queda la foto estática. Para quitarlo: borrar este componente y su línea en la plantilla de la portada.
 */
@Component({
  selector: 'app-follaje-viento',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { position: absolute; inset: 0; z-index: -2; pointer-events: none; overflow: hidden; }
    canvas { display: block; width: 100%; height: 100%; opacity: 0; filter: saturate(1) contrast(1.05) brightness(1.02); }
    canvas.on { opacity: 1; }
    @media (prefers-reduced-motion: no-preference) { canvas { transition: opacity 400ms ease-out; } }
  `,
  template: `<canvas #lienzo aria-hidden="true"></canvas>`,
})
export class FollajeViento {
  private readonly zona = inject(NgZone);
  private readonly anfitrion = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly lienzo = viewChild.required<ElementRef<HTMLCanvasElement>>('lienzo');
  private readonly mov = inject(PortadaMovimiento);

  private gl: WebGLRenderingContext | null = null;
  private programa: WebGLProgram | null = null;
  private unif: Record<string, WebGLUniformLocation | null> = {};
  private texturas: WebGLTexture[] = [];
  private foto: HTMLImageElement | null = null;
  private movil = false;
  private listoGl = false;
  private quitar: (() => void) | null = null;
  private destruido = false;
  private apagado = false;
  private pos: [number, number] = [0.5, 0];
  private tam = { w: 0, h: 0 };
  private cuadrosLentos = 0;
  private cuadrosMedidos = 0;
  private amp = 0;
  private encendido = false;

  private readonly animable: Animable = {
    intervaloMs: 33,
    listo: () => this.listoGl && !this.apagado,
    preparar: () => true,
    avanzar: (dt, t) => this.avanzar(dt, t),
    dibujar: () => this.dibujar(),
    estatico: () => { this.visible(false); },
  };
  private t = 0;

  constructor() {
    const destruir = inject(DestroyRef);
    afterNextRender(() => this.zona.runOutsideAngular(() => void this.iniciar(destruir)));
  }

  private async iniciar(destruir: DestroyRef): Promise<void> {
    const canvas = this.lienzo().nativeElement;
    this.movil = (this.anfitrion.nativeElement.getBoundingClientRect().width || innerWidth) < 640;
    this.animable.intervaloMs = this.movil ? 42 : 33;
    const redim = typeof ResizeObserver === 'function' ? new ResizeObserver(() => { this.medir(); this.mov.redibujar(this.animable); }) : null;
    redim?.observe(this.anfitrion.nativeElement);
    destruir.onDestroy(() => {
      this.destruido = true;
      this.quitar?.();
      redim?.disconnect();
      const gl = this.gl;
      if (gl) { for (const tx of this.texturas) gl.deleteTexture(tx); if (this.programa) gl.deleteProgram(this.programa); }
      this.gl = null;
    });
    if (this.mov.reducido()) return;
    const img = await esperarFotoYOcio(this.anfitrion.nativeElement);
    if (this.destruido || !img) return;
    const mascara = await this.cargarMascara(this.movil ? MASCARA_MOVIL : MASCARA_ESCRITORIO);
    if (this.destruido || !mascara || !this.crearGl(canvas, img, mascara)) return;
    this.foto = img;
    this.medir();
    this.listoGl = true;
    this.quitar = this.mov.registrar(this.animable, this.anfitrion.nativeElement);
  }

  private cargarMascara(url: string): Promise<HTMLImageElement | null> {
    return new Promise((res) => {
      const m = new Image();
      m.onload = () => res(m);
      m.onerror = () => res(null);
      m.src = url;
    });
  }

  private crearGl(canvas: HTMLCanvasElement, foto: HTMLImageElement, mascara: HTMLImageElement): boolean {
    const gl = canvas.getContext('webgl', { alpha: true, premultipliedAlpha: true, antialias: false, depth: false, stencil: false, powerPreference: 'low-power' });
    if (!gl) return false;
    const compilar = (tipo: number, src: string) => {
      const sh = gl.createShader(tipo)!;
      gl.shaderSource(sh, src);
      gl.compileShader(sh);
      return gl.getShaderParameter(sh, gl.COMPILE_STATUS) ? sh : null;
    };
    const v = compilar(gl.VERTEX_SHADER, FOLLAJE_VERTICE), f = compilar(gl.FRAGMENT_SHADER, FOLLAJE_FRAGMENTO);
    if (!v || !f) return false;
    const p = gl.createProgram()!;
    gl.attachShader(p, v); gl.attachShader(p, f); gl.linkProgram(p);
    if (!gl.getProgramParameter(p, gl.LINK_STATUS)) return false;
    gl.useProgram(p);
    for (const n of ['u_tam', 'u_img', 'u_pos', 'u_t', 'u_amp', 'u_temblor', 'u_racha', 'u_pivote', 'u_foto', 'u_mascara']) this.unif[n] = gl.getUniformLocation(p, n);
    const buf = gl.createBuffer();
    gl.bindBuffer(gl.ARRAY_BUFFER, buf);
    gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 1, -1, -1, 1, 1, 1]), gl.STATIC_DRAW);
    const a = gl.getAttribLocation(p, 'a_p');
    gl.enableVertexAttribArray(a);
    gl.vertexAttribPointer(a, 2, gl.FLOAT, false, 0, 0);
    const textura = (unidad: number, src: TexImageSource) => {
      const tx = gl.createTexture()!;
      gl.activeTexture(gl.TEXTURE0 + unidad);
      gl.bindTexture(gl.TEXTURE_2D, tx);
      gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, src);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.LINEAR);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE);
      gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
      this.texturas.push(tx);
    };
    gl.pixelStorei(gl.UNPACK_PREMULTIPLY_ALPHA_WEBGL, 0);
    textura(0, foto);
    textura(1, mascara);
    gl.uniform1i(this.unif['u_foto'], 0);
    gl.uniform1i(this.unif['u_mascara'], 1);
    gl.uniform2f(this.unif['u_pivote'], this.movil ? 0.39 : 0.53, this.movil ? 0.6 : 0.55);
    gl.disable(gl.DEPTH_TEST);
    gl.enable(gl.BLEND);
    gl.blendFunc(gl.ONE, gl.ONE_MINUS_SRC_ALPHA);
    gl.clearColor(0, 0, 0, 0);
    this.gl = gl;
    this.programa = p;
    return true;
  }

  private medir(): void {
    const gl = this.gl, foto = this.foto;
    if (!gl || !foto) return;
    const caja = this.anfitrion.nativeElement.getBoundingClientRect();
    if (caja.width < 1 || caja.height < 1) return;
    const dpr = Math.min(window.devicePixelRatio || 1, this.movil ? 1.5 : 1.75);
    const canvas = this.lienzo().nativeElement;
    const w = Math.round(caja.width * dpr), h = Math.round(caja.height * dpr);
    if (canvas.width !== w || canvas.height !== h) { canvas.width = w; canvas.height = h; }
    gl.viewport(0, 0, w, h);
    this.tam = { w: caja.width, h: caja.height };
    const op = getComputedStyle(foto).objectPosition.split(' ').map((x) => (x.endsWith('%') ? parseFloat(x) / 100 : 0));
    this.pos = [op[0] ?? 0.5, op[1] ?? 0];
  }

  private avanzar(dt: number, t: number): void {
    this.t = t;
    // Si el equipo no da abasto (cuadros muy espaciados de forma sostenida) se deja la foto estática. Se ignoran los saltos
    // por pausa o cambio de pestaña (dt topado en 0.1 s).
    if (dt > 0 && dt < 0.099) {
      this.cuadrosMedidos++;
      if (dt > (this.animable.intervaloMs / 1000) * 2.6) this.cuadrosLentos++;
      if (this.cuadrosMedidos >= 90) {
        if (this.cuadrosLentos > 60) { this.visible(false); this.apagado = true; }
        this.cuadrosMedidos = 0; this.cuadrosLentos = 0;
      }
    }
    this.amp = this.movil ? 2.0 : 3.4;
  }

  /** Con la animación quieta se muestra la foto tal cual (el lienzo se oculta); con movimiento, el lienzo con el follaje desplazado. */
  private visible(si: boolean): void {
    if (this.encendido === si || this.apagado) return;
    this.encendido = si;
    this.lienzo().nativeElement.classList.toggle('on', si);
  }

  private dibujar(): void {
    this.visible(true);
    this.dibujarCon(this.amp, this.movil ? 1.0 : 1.6, rafagaViento(this.t));
  }

  private dibujarCon(amp: number, temblor: number, racha: number): void {
    const gl = this.gl, foto = this.foto;
    if (!gl || !foto || !foto.naturalWidth) return;
    const u = this.unif;
    gl.uniform2f(u['u_tam'], this.tam.w, this.tam.h);
    gl.uniform2f(u['u_img'], foto.naturalWidth, foto.naturalHeight);
    gl.uniform2f(u['u_pos'], this.pos[0], this.pos[1]);
    gl.uniform1f(u['u_t'], this.t);
    gl.uniform1f(u['u_amp'], amp);
    gl.uniform1f(u['u_temblor'], temblor);
    gl.uniform1f(u['u_racha'], racha);
    gl.clear(gl.COLOR_BUFFER_BIT);
    gl.drawArrays(gl.TRIANGLE_STRIP, 0, 4);
  }
}
