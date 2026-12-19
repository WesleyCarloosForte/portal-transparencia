import { TestBed } from '@angular/core/testing';
import { Animable, PortadaMovimiento } from './portada-movimiento';

function animableFalso(): Animable & { dib: ReturnType<typeof vi.fn>; est: ReturnType<typeof vi.fn> } {
  const dib = vi.fn(), est = vi.fn();
  return { intervaloMs: 0, listo: () => true, preparar: () => true, avanzar: vi.fn(), dibujar: dib, estatico: est, dib, est };
}

describe('PortadaMovimiento', () => {
  afterEach(() => vi.restoreAllMocks());

  it('un solo bucle mueve ambas animaciones y la pausa detiene las dos', async () => {
    const mov = TestBed.inject(PortadaMovimiento);
    const a = animableFalso(), b = animableFalso();
    const el = document.createElement('div');
    const quitarA = mov.registrar(a, el), quitarB = mov.registrar(b, el);
    expect(mov.activo()).toBe(true);
    await new Promise((r) => setTimeout(r, 120));
    expect(a.dib).toHaveBeenCalled();
    expect(b.dib).toHaveBeenCalled();
    mov.alternar();
    await new Promise((r) => setTimeout(r, 40));
    const na = a.dib.mock.calls.length, nb = b.dib.mock.calls.length;
    await new Promise((r) => setTimeout(r, 120));
    expect(a.dib.mock.calls.length).toBe(na);
    expect(b.dib.mock.calls.length).toBe(nb);
    expect(a.est).toHaveBeenCalled();
    mov.alternar();
    quitarA(); quitarB();
    expect(mov.activo()).toBe(false);
  });
});
