import { TestBed } from '@angular/core/testing';
import { BanderaTela } from './bandera-tela';
import { PortadaBandera } from './portada-bandera';

function telaFalsa() {
  return { listo: true, cargarTexturas: vi.fn().mockResolvedValue(true), ajustar: vi.fn(), avanzar: vi.fn(), precalentar: vi.fn().mockReturnValue(true), precalentarTodo: vi.fn(), dibujar: vi.fn(), destruir: vi.fn() };
}

describe('PortadaBandera', () => {
  afterEach(() => vi.restoreAllMocks());

  it('sin WebGL no muestra canvas ni botón', async () => {
    vi.spyOn(BanderaTela, 'crear').mockReturnValue(null);
    const fixture = TestBed.createComponent(PortadaBandera);
    await fixture.whenStable();
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('canvas')?.hasAttribute('hidden')).toBe(true);
    expect(el.querySelector('button')).toBeNull();
  });

  it('si fallan las texturas no muestra nada y libera la tela', async () => {
    const tela = telaFalsa();
    tela.cargarTexturas.mockResolvedValue(false);
    vi.spyOn(BanderaTela, 'crear').mockReturnValue(tela as unknown as BanderaTela);
    const fixture = TestBed.createComponent(PortadaBandera);
    await fixture.whenStable();
    await new Promise((r) => setTimeout(r, 320));
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('button')).toBeNull();
    expect(tela.destruir).toHaveBeenCalled();
  });

  it('con WebGL ofrece un botón para pausar y reanudar, y libera la tela al destruirse', async () => {
    const tela = telaFalsa();
    vi.spyOn(BanderaTela, 'crear').mockReturnValue(tela as unknown as BanderaTela);
    const fixture = TestBed.createComponent(PortadaBandera);
    await fixture.whenStable();
    await new Promise((r) => setTimeout(r, 320));
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const boton = el.querySelector('button') as HTMLButtonElement;
    expect(el.querySelector('canvas')?.getAttribute('aria-hidden')).toBe('true');
    expect(boton.getAttribute('aria-label')).toBe('Pausar animación');
    boton.click();
    fixture.detectChanges();
    expect(boton.getAttribute('aria-label')).toBe('Reanudar animación');
    boton.click();
    fixture.detectChanges();
    expect(boton.getAttribute('aria-label')).toBe('Pausar animación');
    fixture.destroy();
    expect(tela.destruir).toHaveBeenCalled();
  });
});
