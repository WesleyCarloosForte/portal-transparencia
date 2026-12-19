import { Injectable, NgZone, inject, signal } from '@angular/core';

/** Algo que se anima en la portada (bandera, follaje). El bucle, la pausa y la visibilidad los lleva `PortadaMovimiento`. */
export interface Animable {
  /** Intervalo mínimo entre cuadros dibujados, en ms. */
  intervaloMs: number;
  listo(): boolean;
  /** Una tanda de precalentado; true cuando terminó. */
  preparar(): boolean;
  avanzar(dt: number, t: number): void;
  dibujar(): void;
  /** Cuadro único para movimiento reducido o pausa. */
  estatico(): void;
}

interface Registro { a: Animable; el: HTMLElement; visible: boolean; ultimo: number; observador: IntersectionObserver | null }

/**
 * Bucle único de la portada: un solo requestAnimationFrame para la bandera y el follaje, con una pausa compartida (el botón
 * existente), IntersectionObserver por elemento y visibilitychange. Con movimiento reducido solo se dibuja un cuadro estático.
 */
@Injectable({ providedIn: 'root' })
export class PortadaMovimiento {
  private readonly zona = inject(NgZone);
  readonly pausado = signal(false);
  readonly reducido = signal(false);
  /** Hay al menos una animación registrada. */
  readonly activo = signal(false);
  private readonly registros: Registro[] = [];
  private documentoVisible = true;
  private cuadro = 0;
  private reloj = 0;
  private ultimoCuadro = 0;

  constructor() {
    const mm = typeof matchMedia === 'function' ? matchMedia('(prefers-reduced-motion: reduce)') : null;
    this.reducido.set(!!mm?.matches);
    mm?.addEventListener?.('change', () => this.zona.run(() => { this.reducido.set(!!mm.matches); this.actualizar(); }));
    if (typeof document !== 'undefined') {
      document.addEventListener('visibilitychange', () => { this.documentoVisible = document.visibilityState !== 'hidden'; this.actualizar(); });
    }
  }

  /** Registra una animación; devuelve la función que la quita. */
  registrar(a: Animable, el: HTMLElement): () => void {
    const r: Registro = { a, el, visible: true, ultimo: 0, observador: null };
    if (typeof IntersectionObserver === 'function') {
      r.observador = new IntersectionObserver((es) => { r.visible = es[es.length - 1]?.isIntersecting ?? true; this.actualizar(); });
      r.observador.observe(el);
    }
    this.registros.push(r);
    this.activo.set(true);
    this.actualizar();
    return () => {
      r.observador?.disconnect();
      const i = this.registros.indexOf(r);
      if (i >= 0) this.registros.splice(i, 1);
      this.activo.set(this.registros.length > 0);
      this.actualizar();
    };
  }

  alternar(): void {
    this.pausado.update((p) => !p);
    this.actualizar();
  }

  /** Redibuja ahora si el bucle no está corriendo (pausa o movimiento reducido), p. ej. tras un cambio de tamaño. */
  redibujar(a: Animable): void {
    if (this.cuadro === 0 && a.listo()) a.dibujar();
  }

  private detener(): void {
    if (this.cuadro) cancelAnimationFrame(this.cuadro);
    this.cuadro = 0;
  }

  private actualizar(): void {
    this.detener();
    if (this.registros.length === 0) return;
    if (this.reducido() || this.pausado()) {
      for (const r of this.registros) this.estatico(r);
      return;
    }
    if (!this.documentoVisible || !this.registros.some((r) => r.visible)) return;
    this.ultimoCuadro = 0;
    this.zona.runOutsideAngular(() => {
      const paso = (ahora: number) => {
        this.cuadro = requestAnimationFrame(paso);
        const dt = this.ultimoCuadro ? Math.min((ahora - this.ultimoCuadro) / 1000, 0.1) : 0;
        this.ultimoCuadro = ahora;
        this.reloj += dt;
        for (const r of this.registros) {
          if (!r.visible) continue;
          if (!r.a.listo()) { r.a.preparar(); continue; }
          if (r.ultimo && ahora - r.ultimo < r.a.intervaloMs) continue;
          const d = r.ultimo ? Math.min((ahora - r.ultimo) / 1000, 0.1) : 0;
          r.ultimo = ahora;
          r.a.avanzar(d, this.reloj);
          r.a.dibujar();
        }
      };
      this.cuadro = requestAnimationFrame(paso);
    });
  }

  private estatico(r: Registro): void {
    const paso = () => {
      if (!this.registros.includes(r)) return;
      if (r.a.listo()) { r.a.estatico(); return; }
      if (r.a.preparar()) { r.a.estatico(); return; }
      requestAnimationFrame(paso);
    };
    this.zona.runOutsideAngular(() => requestAnimationFrame(paso));
  }
}
