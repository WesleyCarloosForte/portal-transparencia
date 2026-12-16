import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { ListadoPublicoPage } from './listado-publico-page';

const vacio = { items: [], total: 0, pagina: 1, tamano: 20 };
const opciones = {
  anios: [{ valor: 2026, total: 3 }, { valor: 2025, total: 1 }],
  meses: [{ valor: 9, total: 2 }],
  tipos: [{ valor: 'nomina', total: 4 }],
  secciones: [{ slug: 'nominas', nombre: 'Nóminas', total: 4 }],
};

describe('ListadoPublicoPage', () => {
  function crear() {
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    const router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const fixture = TestBed.createComponent(ListadoPublicoPage);
    const http = TestBed.inject(HttpTestingController);
    const lista = (): TestRequest => http.expectOne((x) => x.url === '/api/publico/publicaciones');
    const filtros = (): TestRequest => http.expectOne((x) => x.url === '/api/publico/publicaciones/filtros');
    return { fixture, router, http, lista, filtros, el: fixture.nativeElement as HTMLElement };
  }

  it('sección fija: carga con los filtros de la URL y no excluye nada', () => {
    const { fixture, lista, filtros, el } = crear();
    fixture.componentRef.setInput('slug', 'nominas');
    fixture.componentRef.setInput('titulo', 'Nóminas');
    fixture.componentRef.setInput('q', 'sueldos');
    fixture.componentRef.setInput('anio', '2026');
    fixture.componentRef.setInput('mes', '9');
    fixture.componentRef.setInput('tipo', 'nomina');
    fixture.componentRef.setInput('pagina', '2');
    fixture.detectChanges();
    const r = lista();
    expect(r.request.params.get('moduloSlug')).toBe('nominas');
    expect(r.request.params.get('excluirModuloSlug')).toBeNull();
    expect(r.request.params.get('q')).toBe('sueldos');
    expect(r.request.params.get('anioPeriodo')).toBe('2026');
    expect(r.request.params.get('mes')).toBe('9');
    expect(r.request.params.get('tipoDocumento')).toBe('nomina');
    expect(r.request.params.get('pagina')).toBe('2');
    r.flush({ ...vacio, pagina: 2 });
    filtros().flush(opciones);
    fixture.detectChanges();
    expect(el.textContent).toContain('No hay publicaciones que coincidan');
    expect(el.querySelector('#f-seccion')).toBeNull();
  });

  it('regresión: /transparencia/:slug sin título de ruta usa el nombre de la sección en el h1', () => {
    const { fixture, http, lista, filtros, el } = crear();
    fixture.componentRef.setInput('slug', 'fonacide');
    // El router entrega undefined cuando la ruta no define data.titulo.
    fixture.componentRef.setInput('titulo', undefined);
    fixture.detectChanges();
    http.expectOne('/api/publico/modulos/fonacide').flush({ id: '1', parentId: null, slug: 'fonacide', nombre: 'FONACIDE', descripcion: null, orden: 4 });
    lista().flush(vacio);
    filtros().flush(opciones);
    fixture.detectChanges();
    expect(el.querySelector('h1')?.textContent?.trim()).toBe('FONACIDE');
  });

  it('índice sin sección: deja fuera las noticias en el listado y en las opciones', () => {
    const { fixture, http, el } = crear();
    fixture.detectChanges();
    http.match('/api/publico/modulos').forEach((m) => m.flush([{ id: '1', parentId: null, slug: 'nominas', nombre: 'Nóminas', descripcion: null, orden: 1 }]));
    const lista = http.expectOne((x) => x.url === '/api/publico/publicaciones');
    const filtros = http.expectOne((x) => x.url === '/api/publico/publicaciones/filtros');
    expect(lista.request.params.get('excluirModuloSlug')).toBe('noticias-y-actividades');
    expect(lista.request.params.get('moduloSlug')).toBeNull();
    expect(filtros.request.params.get('excluirModuloSlug')).toBe('noticias-y-actividades');
    lista.flush(vacio);
    filtros.flush(opciones);
    fixture.detectChanges();
    expect(el.querySelector('#f-seccion')).not.toBeNull();
    expect(el.textContent).toContain('Secciones');
  });

  it('índice con sección elegida: consulta esa sección y no excluye', () => {
    const { fixture, http, lista, filtros } = crear();
    fixture.componentRef.setInput('seccion', 'noticias-y-actividades');
    fixture.detectChanges();
    http.match('/api/publico/modulos').forEach((m) => m.flush([]));
    const r = lista();
    expect(r.request.params.get('moduloSlug')).toBe('noticias-y-actividades');
    expect(r.request.params.get('excluirModuloSlug')).toBeNull();
    expect(filtros().request.params.get('excluirModuloSlug')).toBeNull();
  });

  it('buscar actualiza la URL y vuelve a la página 1', async () => {
    const { fixture, router, lista, filtros, el } = crear();
    fixture.componentRef.setInput('slug', 'nominas');
    fixture.componentRef.setInput('titulo', 'Nóminas');
    fixture.componentRef.setInput('pagina', '3');
    fixture.detectChanges();
    lista().flush({ ...vacio, pagina: 3 });
    filtros().flush(opciones);
    fixture.detectChanges();
    await fixture.whenStable();
    const q = el.querySelector('#f-q') as HTMLInputElement;
    q.value = 'enero';
    q.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    (el.querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    expect(router.navigate).toHaveBeenCalledWith([], { queryParams: { q: 'enero', anio: null, mes: null, seccion: null, tipo: null, pagina: null }, queryParamsHandling: 'merge' });
  });

  it('elegir un año se aplica al instante y vuelve a la página 1', () => {
    const { fixture, router, lista, filtros, el } = crear();
    fixture.componentRef.setInput('slug', 'nominas');
    fixture.componentRef.setInput('pagina', '4');
    fixture.detectChanges();
    lista().flush({ ...vacio, pagina: 4 });
    filtros().flush(opciones);
    fixture.detectChanges();
    const sel = el.querySelector('#f-anio') as HTMLSelectElement;
    expect(Array.from(sel.options).map((o) => o.text)).toEqual(['Todos los años', '2026 (3)', '2025 (1)']);
    sel.value = sel.options[2].value;
    sel.dispatchEvent(new Event('change'));
    expect(router.navigate).toHaveBeenCalledWith([], { queryParams: { q: null, anio: 2025, mes: null, seccion: null, tipo: null, pagina: null }, queryParamsHandling: 'merge' });
  });

  it('Limpiar filtros quita todo de la URL', () => {
    const { fixture, router, lista, filtros, el } = crear();
    fixture.componentRef.setInput('slug', 'nominas');
    fixture.componentRef.setInput('anio', '2026');
    fixture.componentRef.setInput('tipo', 'nomina');
    fixture.componentRef.setInput('pagina', '2');
    fixture.detectChanges();
    lista().flush({ ...vacio, pagina: 2 });
    filtros().flush(opciones);
    fixture.detectChanges();
    const boton = Array.from(el.querySelectorAll('button')).find((b) => b.textContent?.trim() === 'Limpiar filtros') as HTMLButtonElement;
    expect(boton.disabled).toBe(false);
    boton.click();
    expect(router.navigate).toHaveBeenCalledWith([], { queryParams: { q: null, anio: null, mes: null, seccion: null, tipo: null, pagina: null }, queryParamsHandling: 'merge' });
  });

  it('un valor sin resultados sigue visible como elegido con (0) y el total en cero', () => {
    const { fixture, lista, filtros, el } = crear();
    fixture.componentRef.setInput('slug', 'nominas');
    fixture.componentRef.setInput('anio', '1999');
    fixture.detectChanges();
    lista().flush(vacio);
    filtros().flush(opciones);
    fixture.detectChanges();
    const sel = el.querySelector('#f-anio') as HTMLSelectElement;
    expect(Array.from(sel.options).map((o) => o.text)).toContain('1999 (0)');
    expect(el.textContent).toContain('0 documentos');
    expect(el.textContent).toContain('Quitar los filtros');
  });

  it('error al cargar: mensaje claro (429) y reintento', () => {
    const { fixture, http, lista, filtros, el } = crear();
    fixture.componentRef.setInput('slug', 'nominas');
    fixture.detectChanges();
    lista().flush(null, { status: 429, statusText: 'Too Many Requests' });
    filtros().flush(opciones);
    fixture.detectChanges();
    expect(el.textContent).toContain('Demasiados');
    (Array.from(el.querySelectorAll('button')).find((b) => b.textContent?.trim() === 'Reintentar') as HTMLButtonElement).click();
    http.expectOne((x) => x.url === '/api/publico/publicaciones').flush(vacio);
  });

  it('los enlaces de la lista llevan "desde" con la ruta y los filtros', () => {
    const { fixture, lista, filtros, el } = crear();
    fixture.componentRef.setInput('slug', 'nominas');
    fixture.componentRef.setInput('anio', '2026');
    fixture.componentRef.setInput('pagina', '2');
    fixture.detectChanges();
    lista().flush({
      items: [{ id: 'p', slugId: 'p-1', titulo: 'Nómina', resumen: null, tipoDocumento: null, dependencia: null, fechaDocumento: null, tipoPeriodo: 'mensual', anioPeriodo: 2026, numeroPeriodo: 9, version: 1, publicadoEnUtc: '2026-01-01T00:00:00Z', modulos: [], archivos: [] }],
      total: 21, pagina: 2, tamano: 20,
    });
    filtros().flush(opciones);
    fixture.detectChanges();
    const a = el.querySelector('a.titulo') as HTMLAnchorElement;
    expect(a.getAttribute('href')).toBe('/publicaciones/p-1?desde=%2Fnominas%3Fanio%3D2026%26pagina%3D2');
  });
});
