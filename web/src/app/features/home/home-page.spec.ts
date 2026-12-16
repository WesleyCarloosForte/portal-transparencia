import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { HomePage } from './home-page';

const foto = { archivoId: 'a1', orden: 1, etiqueta: null, nombre: 'f.jpg', tipoValidado: 'jpeg', tamanoBytes: 10, sha256: 'x' };
const pub = (id: string, over: object = {}) => ({
  id, slugId: `n-${id}`, titulo: `Título ${id}`, resumen: null, tipoDocumento: null, dependencia: null, fechaDocumento: '2025-09-04',
  tipoPeriodo: null, anioPeriodo: null, numeroPeriodo: null, version: 1, publicadoEnUtc: '2026-12-01T10:00:00Z', modulos: [], archivos: [], ...over,
});
const pagina = (items: object[]) => ({ items, total: items.length, pagina: 1, tamano: 3 });

describe('HomePage', () => {
  function crear() {
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    const router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const fixture = TestBed.createComponent(HomePage);
    fixture.detectChanges();
    return { fixture, router, http: TestBed.inject(HttpTestingController), el: fixture.nativeElement as HTMLElement };
  }
  const publicaciones = (http: HttpTestingController) => http.match((r) => r.url === '/api/publico/publicaciones');

  it('muestra el título, el buscador, los cuatro accesos y los enlaces a secciones reales', () => {
    const { fixture, el, http } = crear();
    publicaciones(http).forEach((r) => r.flush(pagina([])));
    fixture.detectChanges();
    expect(el.querySelector('h1')?.textContent).toContain('Una ciudad que crece. Un municipio cerca de vos.');
    expect(el.querySelector('#buscar-portada')).not.toBeNull();
    expect(el.querySelector('form button[type="submit"]')?.textContent).toContain('Buscar');
    const accesos = Array.from(el.querySelectorAll('.accesos a')).map((a) => a.getAttribute('href'));
    expect(accesos).toEqual(['/servicios', '/transparencia', '/autoridades', '/contacto']);
    const rapidos = Array.from(el.querySelectorAll('.rapidos a')).map((a) => a.getAttribute('href'));
    expect(rapidos).toContain('/transparencia/ordenanzas-y-presupuesto');
    expect(rapidos).toContain('/transparencia/rendicion-de-cuentas-cgr');
    expect(el.querySelector('app-portada-ciudad a[href="/ciudad"]')).not.toBeNull();
    expect(el.querySelector('app-portada-contacto a[href="/contacto"]')).not.toBeNull();
    expect(el.querySelector('a[href="https://informacionpublica.paraguay.gov.py/"]')).not.toBeNull();
  });

  it('la búsqueda lleva a /transparencia con q', () => {
    const { fixture, router, http, el } = crear();
    publicaciones(http).forEach((r) => r.flush(pagina([])));
    const input = el.querySelector('#buscar-portada') as HTMLInputElement;
    input.value = ' sueldos ';
    input.dispatchEvent(new Event('input'));
    (el.querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    expect(router.navigate).toHaveBeenCalledWith(['/transparencia'], { queryParams: { q: 'sueldos' } });
    fixture.detectChanges();
  });

  it('pide las 3 noticias por fecha y muestra foto, fecha original y título', () => {
    const { fixture, http, el } = crear();
    const reqs = publicaciones(http);
    const noticias = reqs.find((r) => r.request.params.get('moduloSlug') === 'noticias-y-actividades')!;
    expect(noticias.request.params.get('orden')).toBe('fecha');
    expect(noticias.request.params.get('tamano')).toBe('3');
    noticias.flush(pagina([pub('1', { archivos: [foto] }), pub('2', { fechaDocumento: null, anioPeriodo: 2024 }), pub('3', { fechaDocumento: null })]));
    reqs.filter((r) => r !== noticias).forEach((r) => r.flush(pagina([])));
    fixture.detectChanges();
    const tarjetas = el.querySelectorAll('app-portada-noticias app-tarjeta-noticia');
    expect(tarjetas.length).toBe(3);
    expect(tarjetas[0].querySelector('img')?.getAttribute('src')).toBe('/api/publico/publicaciones/1/archivos/a1/descargar?disposicion=inline');
    expect(tarjetas[0].querySelector('img')?.getAttribute('loading')).toBe('lazy');
    expect(tarjetas[0].textContent).toContain('4 de setiembre de 2025');
    expect(tarjetas[1].querySelector('img')).toBeNull();
    expect(tarjetas[1].textContent).toContain('2024');
    expect(tarjetas[2].textContent).toContain('Fecha no informada');
    expect(tarjetas[2].textContent).not.toContain('2026');
  });

  it('si fallan las noticias, solo falla ese bloque', () => {
    const { fixture, http, el } = crear();
    const reqs = publicaciones(http);
    const noticias = reqs.find((r) => r.request.params.get('moduloSlug') === 'noticias-y-actividades')!;
    noticias.flush(null, { status: 500, statusText: 'Error' });
    reqs.filter((r) => r !== noticias).forEach((r) => r.flush(pagina([pub('9', { tipoPeriodo: 'mensual', anioPeriodo: 2026, numeroPeriodo: 3 })])));
    fixture.detectChanges();
    expect(el.querySelector('app-portada-noticias [role="alert"]')).not.toBeNull();
    expect(el.querySelector('app-portada-transparencia [role="alert"]')).toBeNull();
    expect(el.querySelector('app-portada-transparencia')?.textContent).toContain('Título 9');
    expect(el.querySelector('app-portada-transparencia')?.textContent).toContain('marzo de 2026');
  });

  it('los últimos documentos piden a la API dejar fuera las noticias', () => {
    const { fixture, http, el } = crear();
    const reqs = publicaciones(http);
    const docs = reqs.find((r) => r.request.params.get('moduloSlug') === null)!;
    expect(docs.request.params.get('excluirModuloSlug')).toBe('noticias-y-actividades');
    docs.flush(pagina([pub('d', { modulos: [{ id: 'm2', slug: 'nominas', nombre: 'Nóminas' }] })]));
    reqs.filter((r) => r !== docs).forEach((r) => r.flush(pagina([])));
    fixture.detectChanges();
    expect(el.querySelector('app-portada-transparencia')!.textContent).toContain('Título d');
  });
});
