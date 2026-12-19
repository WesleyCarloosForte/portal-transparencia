import { TestBed } from '@angular/core/testing';
import { FollajeViento } from './follaje-viento';
import { rafagaViento } from './viento';

describe('FollajeViento', () => {
  it('sin WebGL ni foto no rompe y deja el lienzo oculto', async () => {
    const fixture = TestBed.createComponent(FollajeViento);
    await fixture.whenStable();
    await new Promise((r) => setTimeout(r, 300));
    fixture.detectChanges();
    const canvas = (fixture.nativeElement as HTMLElement).querySelector('canvas') as HTMLCanvasElement;
    expect(canvas.getAttribute('aria-hidden')).toBe('true');
    expect(canvas.classList.contains('on')).toBe(false);
    fixture.destroy();
  });

  it('la ráfaga de viento compartida se mantiene acotada y es determinista', () => {
    for (let t = 0; t < 600; t += 0.5) {
      const g = rafagaViento(t);
      expect(g).toBeGreaterThan(0.4);
      expect(g).toBeLessThan(1.6);
      expect(rafagaViento(t)).toBe(g);
    }
  });
});
