import { TestBed } from '@angular/core/testing';
import { RanuraControlesVisor } from './ranura-controles-visor';
import { ContextoVisor } from './contexto-visor';
import { LectorPdf } from './lector-pdf';
import { PDFJS_CARGADOR } from './pdfjs-cargador';

interface Falsos { destruir: ReturnType<typeof vi.fn>; cancelar: ReturnType<typeof vi.fn>; opciones: unknown[]; paginasPedidas: number[] }

function libFalsa(paginas: number, fallar?: { name: string }) {
  const f: Falsos = { destruir: vi.fn().mockResolvedValue(undefined), cancelar: vi.fn(), opciones: [], paginasPedidas: [] };
  const pagina = (n: number) => ({
    getViewport: ({ scale }: { scale: number }) => ({ width: 600 * scale, height: 800 * scale }),
    render: () => ({ promise: Promise.resolve(), cancel: f.cancelar }),
    cleanup: vi.fn(),
    n,
  });
  const lib = {
    GlobalWorkerOptions: { workerSrc: '' },
    getDocument: (o: unknown) => {
      f.opciones.push(o);
      return {
        promise: fallar ? Promise.reject(fallar) : Promise.resolve({ numPages: paginas, getPage: (n: number) => { f.paginasPedidas.push(n); return Promise.resolve(pagina(n)); } }),
        destroy: f.destruir,
      };
    },
  };
  return { lib, f };
}


function montarControles() {
  const plantilla = TestBed.inject(RanuraControlesVisor).plantilla();
  if (!plantilla) throw new Error('El lector no registró controles.');
  const vista = plantilla.createEmbeddedView({});
  const div = document.createElement('div');
  vista.rootNodes.forEach((n) => div.appendChild(n));
  return { div, refrescar: () => vista.detectChanges() };
}
const porEtiqueta = (d: HTMLElement, e: string) => d.querySelector(`[aria-label="${e}"]`) as HTMLButtonElement;

function crear(lib: unknown) {
  TestBed.configureTestingModule({ providers: [RanuraControlesVisor, { provide: PDFJS_CARGADOR, useValue: () => Promise.resolve(lib) }] });
  vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue({} as CanvasRenderingContext2D);
  const contexto: ContextoVisor = { nombre: 'acta.pdf', tipoValidado: 'pdf', tamanoBytes: 1000, urlVer: '/api/x/descargar?disposicion=inline', urlDescarga: '/api/x/descargar' };
  const fixture = TestBed.createComponent(LectorPdf);
  fixture.componentRef.setInput('contexto', contexto);
  fixture.detectChanges();
  return fixture;
}
const esperar = async (f: { whenStable(): Promise<unknown>; detectChanges(): void }) => { await f.whenStable(); await new Promise((r) => setTimeout(r, 20)); f.detectChanges(); };

describe('LectorPdf', () => {
  afterEach(() => vi.restoreAllMocks());

  it('muestra cargando, luego controles y marcos de página; usa la URL inline y sin eval ni CDN', async () => {
    const { lib, f } = libFalsa(3);
    const fx = crear(lib);
    expect(fx.nativeElement.textContent).toContain('Cargando documento');
    await esperar(fx);
    const c = montarControles(); c.refrescar();
    expect(porEtiqueta(c.div, 'Página siguiente')).not.toBeNull();
    expect(c.div.textContent).toContain('/ 3');
    expect(fx.nativeElement.querySelectorAll('[data-pagina]').length).toBe(3);
    const o = f.opciones[0] as { url: string; cMapUrl: string; standardFontDataUrl: string };
    expect(o.url).toBe('/api/x/descargar?disposicion=inline');
    expect(o.cMapUrl.startsWith('/pdfjs/')).toBe(true);
    expect(o.standardFontDataUrl.startsWith('/pdfjs/')).toBe(true);
    expect(fx.nativeElement.querySelector('iframe, object, embed')).toBeNull();
  });

  it('pinta las páginas con canvas y navega con los botones de icono', async () => {
    const { lib } = libFalsa(3);
    const fx = crear(lib);
    await esperar(fx);
    expect(fx.nativeElement.querySelector('[data-pagina="1"] canvas')).not.toBeNull();
    const c = montarControles(); c.refrescar();
    // Sin texto visible: solo icono (aria-hidden), con aria-label y title.
    const ant = porEtiqueta(c.div, 'Página anterior');
    expect(ant.textContent!.trim()).toBe('');
    expect(ant.getAttribute('title')).toBe('Anterior');
    expect(ant.querySelector('svg')?.getAttribute('aria-hidden')).toBe('true');
    // jsdom no calcula layout (todo mide 0): el lector queda al final; se navega hacia atrás.
    ant.click();
    fx.detectChanges(); c.refrescar();
    expect((c.div.querySelector('input[type=number]') as HTMLInputElement).value).toBe('2');
  });

  it('zoom: acercar sube el porcentaje y ajustar lo restablece', async () => {
    const { lib } = libFalsa(1);
    const fx = crear(lib);
    await esperar(fx);
    const c = montarControles(); c.refrescar();
    const pct = () => (c.div.querySelector('.visor-dato') as HTMLElement).textContent!.trim();
    const antes = pct();
    porEtiqueta(c.div, 'Acercar').click(); fx.detectChanges(); c.refrescar();
    expect(parseInt(pct())).toBeGreaterThan(parseInt(antes));
    porEtiqueta(c.div, 'Ajustar al ancho').click(); fx.detectChanges(); c.refrescar();
    expect(pct()).toBe(antes);
  });

  it('error con reintento: PDF dañado muestra mensaje y vuelve a pedir', async () => {
    const mala = libFalsa(0, { name: 'InvalidPDFException' });
    const fx = crear(mala.lib);
    await esperar(fx);
    expect(fx.nativeElement.querySelector('[role="alert"]')?.textContent).toContain('no es válido o está dañado');
    (fx.nativeElement.querySelector('[role="alert"] button') as HTMLButtonElement).click();
    await esperar(fx);
    expect(mala.f.opciones.length).toBe(2);
  });

  it('PDF protegido con contraseña: mensaje claro', async () => {
    const fx = crear(libFalsa(0, { name: 'PasswordException' }).lib);
    await esperar(fx);
    expect(fx.nativeElement.textContent).toContain('protegido con contraseña');
  });

  it('vacío: PDF sin páginas', async () => {
    const fx = crear(libFalsa(0).lib);
    await esperar(fx);
    expect(fx.nativeElement.textContent).toContain('no tiene páginas');
  });

  it('al destruir libera pdf.js: destruye la tarea y quita los lienzos', async () => {
    const { lib, f } = libFalsa(2);
    const fx = crear(lib);
    await esperar(fx);
    const lienzo = fx.nativeElement.querySelector('canvas') as HTMLCanvasElement;
    expect(lienzo.width).toBeGreaterThan(0);
    fx.destroy();
    expect(f.destruir).toHaveBeenCalled();
    expect(lienzo.width).toBe(0);
  });
});
