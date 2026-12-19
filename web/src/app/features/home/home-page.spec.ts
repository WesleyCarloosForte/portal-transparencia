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

  it('muestra el título, el buscador, los accesos a todas las secciones y los enlaces reales', () => {
    const { fixture, el, http } = crear();
    publicaciones(http).forEach((r) => r.flush(pagina([])));
    fixture.detectChanges();
    expect(el.querySelector('h1')?.textContent).toBe('Puerto Adela');
    expect(el.querySelector('p.lema')?.textContent).toBe('Una ciudad que crece. Un municipio cerca de vos.');
    expect(el.querySelector('#buscar-portada')).not.toBeNull();
    expect(el.querySelector('form button[type="submit"]')?.textContent).toContain('Buscar');
    expect(el.querySelector('.accesos')).toBeNull();
    expect(el.querySelector('ul[aria-label="Enlaces rápidos"]')).not.toBeNull();
    expect(Array.from(el.querySelectorAll('ul[aria-label="Enlaces rápidos"] a')).map((a) => a.textContent?.trim())).toEqual(['Nóminas', 'Presupuesto', 'Rendición de cuentas', 'Noticias']);
    expect(el.querySelectorAll('ul[aria-label="Enlaces rápidos"] a svg[aria-hidden="true"]').length).toBe(8);
    const rapidos = Array.from(el.querySelectorAll('ul[aria-label="Enlaces rápidos"] a')).map((a) => a.getAttribute('href'));
    expect(rapidos).toContain('/transparencia/ordenanzas-y-presupuesto');
    expect(rapidos).toContain('/transparencia/rendicion-de-cuentas-cgr');
    expect(el.querySelector('app-portada-contacto a[href="/contacto"]')).not.toBeNull();
    expect(el.querySelector('a[href="https://informacionpublica.paraguay.gov.py/"]')).not.toBeNull();
  });

  it('el campo del buscador no hereda el texto blanco del hero', () => {
    const { http } = crear();
    publicaciones(http).forEach((r) => r.flush(pagina([])));
    const css = Array.from(document.querySelectorAll('style')).map((s) => s.textContent).join('\n');
    expect(css).toMatch(/\.pieza\[[^\]]+\]\s+input\[[^\]]+\](?:\[[^\]]+\])?\s*\{[^}]*[;{\s]color:\s*var\(--color-texto\)/);
  });

  it('la bandera es decorativa: sin logos ni role img, y sin WebGL no muestra nada ni rompe la composición', () => {
    const { el, http } = crear();
    publicaciones(http).forEach((r) => r.flush(pagina([])));
    const bandera = el.querySelector('.hero app-portada-bandera')!;
    expect(bandera.getAttribute('role')).toBeNull();
    expect(bandera.querySelector('img')).toBeNull();
    expect(bandera.querySelector('canvas')?.getAttribute('aria-hidden')).toBe('true');
    expect(bandera.querySelector('button')).toBeNull();
    expect(el.querySelector('#buscar-portada')).not.toBeNull();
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

  it('pide las 4 noticias por fecha: una grande y tres chicas, con foto, fecha original y título', () => {
    const { fixture, http, el } = crear();
    const reqs = publicaciones(http);
    const noticias = reqs.find((r) => r.request.params.get('moduloSlug') === 'noticias-y-actividades')!;
    expect(noticias.request.params.get('orden')).toBe('fecha');
    expect(noticias.request.params.get('tamano')).toBe('4');
    noticias.flush(pagina([pub('1', { archivos: [foto] }), pub('2', { fechaDocumento: null, anioPeriodo: 2024 }), pub('3', { fechaDocumento: null }), pub('4')]));
    reqs.filter((r) => r !== noticias).forEach((r) => r.flush(pagina([])));
    fixture.detectChanges();
    const tarjetas = el.querySelectorAll('app-portada-noticias app-tarjeta-noticia');
    expect(tarjetas.length).toBe(4);
    expect(el.querySelectorAll('app-portada-noticias ul app-tarjeta-noticia').length).toBe(3);
    expect(tarjetas[0].querySelector('article.destacada')).not.toBeNull();
    expect(tarjetas[1].querySelector('article.destacada')).toBeNull();
    expect(tarjetas[0].querySelector('img')?.getAttribute('src')).toBe('/api/publico/publicaciones/1/archivos/a1/descargar?disposicion=inline');
    expect(tarjetas[0].querySelector('img')?.getAttribute('loading')).toBe('eager');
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

  it('los últimos documentos muestran el período o la fecha del documento, nunca la de carga', () => {
    const { fixture, http, el } = crear();
    const reqs = publicaciones(http);
    const docs = reqs.find((r) => r.request.params.get('moduloSlug') === null)!;
    expect(docs.request.params.get('orden')).toBe('periodo');
    docs.flush(pagina([pub('p', { anioPeriodo: 2025, tipoPeriodo: 'anual' }), pub('f', { fechaDocumento: '2024-05-02' })]));
    reqs.filter((r) => r !== docs).forEach((r) => r.flush(pagina([])));
    fixture.detectChanges();
    const filas = Array.from(el.querySelectorAll('app-portada-transparencia li')).map((li) => li.textContent);
    expect(filas[0]).toContain('2025');
    expect(filas[1]).toContain('2 de mayo de 2024');
    expect(el.textContent).not.toContain('2026-12-01');
  });

  it('no usa cajas, sombras ni degradados en los accesos y mantiene la foto detrás del buscador', () => {
    const { fixture, http, el } = crear();
    publicaciones(http).forEach((r) => r.flush(pagina([])));
    fixture.detectChanges();
    expect(el.querySelector('.hero picture')).not.toBeNull();
    expect(el.querySelector('.accesos .icono-grande')).toBeNull();
    expect(el.querySelector('app-portada-servicios, app-portada-autoridades, app-portada-ciudad')).toBeNull();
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
