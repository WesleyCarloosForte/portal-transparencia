import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { NoticiasPage } from './noticias-page';

const pub = (id: number) => ({
  id: String(id), slugId: `n-${id}`, titulo: `Noticia ${id}`, resumen: null, tipoDocumento: null, dependencia: null, fechaDocumento: '2025-03-10',
  tipoPeriodo: null, anioPeriodo: 2025, numeroPeriodo: null, version: 1, publicadoEnUtc: '2026-12-01T10:00:00Z', modulos: [], archivos: [],
});
const FILTROS = { anios: [{ valor: 2025, total: 5 }, { valor: 2024, total: 2 }], meses: [], tipos: [], secciones: [] };

describe('NoticiasPage', () => {
  function crear(inputs: Record<string, string> = {}) {
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    const router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const fixture = TestBed.createComponent(NoticiasPage);
    for (const [k, v] of Object.entries(inputs)) fixture.componentRef.setInput(k, v);
    fixture.detectChanges();
    return { fixture, router, http: TestBed.inject(HttpTestingController), el: fixture.nativeElement as HTMLElement };
  }
  const lista = (http: HttpTestingController) => http.expectOne((x) => x.url === '/api/publico/publicaciones');
  const filtros = (http: HttpTestingController) => http.expectOne((x) => x.url === '/api/publico/publicaciones/filtros');

  it('carga 12 por página, por fecha, con los filtros de la URL, y ofrece años reales', () => {
    const { fixture, http, el } = crear({ q: 'obra', anio: '2025', pagina: '2' });
    const r = lista(http);
    expect(r.request.params.get('moduloSlug')).toBe('noticias-y-actividades');
    expect(r.request.params.get('orden')).toBe('fecha');
    expect(r.request.params.get('tamano')).toBe('12');
    expect(r.request.params.get('pagina')).toBe('2');
    expect(r.request.params.get('q')).toBe('obra');
    expect(r.request.params.get('anioPeriodo')).toBe('2025');
    const f = filtros(http);
    expect(f.request.params.get('anioPeriodo')).toBeNull();
    r.flush({ items: [pub(1), pub(2)], total: 14, pagina: 2, tamano: 12 });
    f.flush(FILTROS);
    fixture.detectChanges();
    expect(el.querySelectorAll('app-tarjeta-noticia').length).toBe(2);
    const opciones = Array.from(el.querySelectorAll('#n-anio option')).map((o) => o.textContent?.trim());
    expect(opciones).toEqual(['Todos los años', '2025 (5)', '2024 (2)']);
    expect(el.textContent).toContain('Página 2 de 2');
    expect(el.querySelector('app-tarjeta-noticia a')?.getAttribute('href')).toBe('/publicaciones/n-1');
  });

  it('al elegir un año actualiza la URL y vuelve a la página 1', () => {
    const { fixture, router, http, el } = crear();
    lista(http).flush({ items: [], total: 0, pagina: 1, tamano: 12 });
    filtros(http).flush(FILTROS);
    fixture.detectChanges();
    const sel = el.querySelector('#n-anio') as HTMLSelectElement;
    sel.value = sel.options[1].value;
    sel.dispatchEvent(new Event('change'));
    expect(router.navigate).toHaveBeenCalledWith([], { queryParams: { q: null, anio: 2025, pagina: null }, queryParamsHandling: 'merge' });
  });

  it('si falla la lista muestra un mensaje claro y deja reintentar', () => {
    const { fixture, http, el } = crear();
    lista(http).flush(null, { status: 429, statusText: 'Too Many Requests' });
    filtros(http).flush(FILTROS);
    fixture.detectChanges();
    expect(el.querySelector('[role="alert"]')?.textContent).toContain('Demasiados');
    expect(el.textContent).toContain('Reintentar');
  });

  it('si fallan solo los años, las noticias siguen visibles', () => {
    const { fixture, http, el } = crear();
    lista(http).flush({ items: [pub(1)], total: 1, pagina: 1, tamano: 12 });
    filtros(http).flush(null, { status: 500, statusText: 'Error' });
    fixture.detectChanges();
    expect(el.querySelectorAll('app-tarjeta-noticia').length).toBe(1);
    expect(el.textContent).toContain('No se pudieron cargar los años.');
  });
});
