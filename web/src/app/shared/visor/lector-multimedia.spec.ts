import { TestBed } from '@angular/core/testing';
import { ContextoVisor } from './contexto-visor';
import { RanuraControlesVisor } from './ranura-controles-visor';
import { LectorImagen } from './lector-imagen';
import { LectorSinVista } from './lector-sin-vista';
import { LectorVideo } from './lector-video';

const ctx = (tipo: string, extra: Partial<ContextoVisor> = {}): ContextoVisor => ({
  nombre: `muestra.${tipo}`, tipoValidado: tipo, tamanoBytes: 500, urlVer: `/api/x/descargar?disposicion=inline`, urlDescarga: '/api/x/descargar', ...extra,
});

function montar<T>(tipo: new () => T, contexto: ContextoVisor) {
  TestBed.configureTestingModule({ providers: [RanuraControlesVisor] });
  const f = TestBed.createComponent(tipo);
  f.componentRef.setInput('contexto', contexto);
  f.detectChanges();
  return f;
}

describe('LectorImagen', () => {
  it('SVG y PNG se muestran con <img>; nunca se inserta marcado en el HTML', () => {
    const f = montar(LectorImagen, ctx('svg'));
    const img = f.nativeElement.querySelector('img') as HTMLImageElement;
    expect(img.getAttribute('src')).toBe('/api/x/descargar?disposicion=inline');
    expect(f.nativeElement.querySelector('svg, object, embed, iframe')).toBeNull();
    expect(img.getAttribute('alt')).toContain('muestra.svg');
  });

  it('estados: cargando, error con reintento y ok', () => {
    const f = montar(LectorImagen, ctx('png'));
    expect(f.nativeElement.textContent).toContain('Cargando imagen');
    f.nativeElement.querySelector('img').dispatchEvent(new Event('error'));
    f.detectChanges();
    expect(f.nativeElement.querySelector('[role="alert"]')?.textContent).toContain('No se pudo cargar la imagen');
    (f.nativeElement.querySelector('[role="alert"] button') as HTMLButtonElement).click();
    f.detectChanges();
    expect(f.nativeElement.textContent).toContain('Cargando imagen');
    f.nativeElement.querySelector('img').dispatchEvent(new Event('load'));
    f.detectChanges();
    expect(f.nativeElement.textContent).not.toContain('Cargando imagen');
  });

  it('zoom con botones de icono: acercar, alejar y ajustar', () => {
    const f = montar(LectorImagen, ctx('jpeg'));
    const plantilla = TestBed.inject(RanuraControlesVisor).plantilla()!;
    const vista = plantilla.createEmbeddedView({});
    const div = document.createElement('div');
    vista.rootNodes.forEach((n) => div.appendChild(n));
    vista.detectChanges();
    const b = (e: string) => div.querySelector(`[aria-label="${e}"]`) as HTMLButtonElement;
    expect(b('Alejar').disabled).toBe(true);
    expect(b('Acercar').textContent!.trim()).toBe('');
    b('Acercar').click(); f.detectChanges(); vista.detectChanges();
    expect(div.textContent).toContain('150%');
    expect((f.nativeElement.querySelector('img') as HTMLElement).style.width).toBe('150%');
    b('Ajustar a la pantalla').click(); f.detectChanges(); vista.detectChanges();
    expect(div.textContent).toContain('100%');
  });

  it('vacío: archivo de 0 bytes', () => {
    const f = montar(LectorImagen, ctx('png', { tamanoBytes: 0 }));
    expect(f.nativeElement.textContent).toContain('está vacío');
    expect(f.nativeElement.querySelector('img')).toBeNull();
  });
});

describe('LectorVideo', () => {
  it('video con controles, preload metadata y sin reproducción automática', () => {
    const f = montar(LectorVideo, ctx('mp4'));
    const v = f.nativeElement.querySelector('video') as HTMLVideoElement;
    expect(v.hasAttribute('controls')).toBe(true);
    expect(v.getAttribute('preload')).toBe('metadata');
    expect(v.hasAttribute('autoplay')).toBe(false);
    expect(v.getAttribute('src')).toBe('/api/x/descargar?disposicion=inline');
  });

  it('error con reintento', () => {
    const f = montar(LectorVideo, ctx('mp4'));
    f.nativeElement.querySelector('video').dispatchEvent(new Event('error'));
    f.detectChanges();
    expect(f.nativeElement.querySelector('[role="alert"]')?.textContent).toContain('No se pudo cargar el video');
    expect(f.nativeElement.querySelector('[role="alert"] button')).not.toBeNull();
  });

  it('al destruir detiene el video y suelta la conexión (quita src y llama load)', () => {
    const pausa = vi.fn();
    const carga = vi.fn();
    vi.spyOn(HTMLMediaElement.prototype, 'pause').mockImplementation(pausa);
    vi.spyOn(HTMLMediaElement.prototype, 'load').mockImplementation(carga);
    const f = montar(LectorVideo, ctx('mp4'));
    const v = f.nativeElement.querySelector('video') as HTMLVideoElement;
    f.destroy();
    expect(pausa).toHaveBeenCalled();
    expect(carga).toHaveBeenCalled();
    expect(v.hasAttribute('src')).toBe(false);
    vi.restoreAllMocks();
  });

  it('vacío: archivo de 0 bytes', () => {
    const f = montar(LectorVideo, ctx('mp4', { tamanoBytes: 0 }));
    expect(f.nativeElement.textContent).toContain('está vacío');
  });
});

describe('LectorSinVista', () => {
  it('dice claramente que no se puede previsualizar', () => {
    const f = montar(LectorSinVista, ctx('pptx'));
    expect(f.nativeElement.textContent).toContain('Este formato no se puede previsualizar');
    expect(f.nativeElement.textContent).toContain('PPTX');
  });
});
