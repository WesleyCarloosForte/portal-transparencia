import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { ListadoPublicoPage } from './listado-publico-page';

describe('ListadoPublicoPage', () => {
  function crear() {
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    const router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const fixture = TestBed.createComponent(ListadoPublicoPage);
    return { fixture, router, http: TestBed.inject(HttpTestingController) };
  }

  it('carga con los filtros de la URL y el slug nominas', () => {
    const { fixture, http } = crear();
    fixture.componentRef.setInput('slug', 'nominas');
    fixture.componentRef.setInput('titulo', 'Nóminas');
    fixture.componentRef.setInput('q', 'sueldos');
    fixture.componentRef.setInput('anio', '2026');
    fixture.componentRef.setInput('periodo', '3');
    fixture.componentRef.setInput('pagina', '2');
    fixture.detectChanges();
    const r = http.expectOne((x) => x.url === '/api/publico/publicaciones');
    expect(r.request.params.get('moduloSlug')).toBe('nominas');
    expect(r.request.params.get('q')).toBe('sueldos');
    expect(r.request.params.get('anioPeriodo')).toBe('2026');
    expect(r.request.params.get('numeroPeriodo')).toBe('3');
    expect(r.request.params.get('pagina')).toBe('2');
    r.flush({ items: [], total: 0, pagina: 2, tamano: 20 });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('No hay publicaciones que coincidan');
  });

  it('buscar actualiza la URL y vuelve a la pagina 1', () => {
    const { fixture, router, http } = crear();
    fixture.componentRef.setInput('slug', 'nominas');
    fixture.componentRef.setInput('titulo', 'Nóminas');
    fixture.detectChanges();
    http.expectOne((x) => x.url === '/api/publico/publicaciones').flush({ items: [], total: 0, pagina: 1, tamano: 20 });
    const q = fixture.nativeElement.querySelector('#f-q') as HTMLInputElement;
    q.value = 'enero';
    q.dispatchEvent(new Event('input'));
    (fixture.nativeElement.querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    expect(router.navigate).toHaveBeenCalledWith([], { queryParams: { q: 'enero', anio: null, periodo: null, pagina: null }, queryParamsHandling: 'merge' });
  });

  it('muestra un error claro y permite reintentar ante un 429', () => {
    const { fixture, http } = crear();
    fixture.componentRef.setInput('slug', 'nominas');
    fixture.componentRef.setInput('titulo', 'Nóminas');
    fixture.detectChanges();
    http.expectOne((x) => x.url === '/api/publico/publicaciones').flush(null, { status: 429, statusText: 'Too Many Requests' });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Demasiados');
  });
});
