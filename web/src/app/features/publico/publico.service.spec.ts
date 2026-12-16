import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { PublicoService } from './publico.service';

describe('PublicoService', () => {
  let svc: PublicoService;
  let http: HttpTestingController;
  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    svc = TestBed.inject(PublicoService);
    http = TestBed.inject(HttpTestingController);
  });
  afterEach(() => http.verify());

  it('publicaciones filtra por modulo, texto, anio y periodo', () => {
    svc.publicaciones({ pagina: 1, tamano: 20, moduloSlug: 'nominas', q: ' sueldos ', anioPeriodo: 2026, numeroPeriodo: 3 }).subscribe();
    const r = http.expectOne((x) => x.url === '/api/publico/publicaciones');
    expect(r.request.params.get('moduloSlug')).toBe('nominas');
    expect(r.request.params.get('q')).toBe('sueldos');
    expect(r.request.params.get('anioPeriodo')).toBe('2026');
    expect(r.request.params.get('numeroPeriodo')).toBe('3');
    r.flush({ items: [], total: 0, pagina: 1, tamano: 20 });
  });

  it('ficha y descarga usan las rutas publicas', () => {
    svc.publicacion('nomina-1').subscribe();
    http.expectOne('/api/publico/publicaciones/nomina-1').flush({});
    expect(svc.urlDescarga('p-1', 'a-1')).toBe('/api/publico/publicaciones/p-1/archivos/a-1/descargar');
  });

  it('urlVer pide disposicion inline y paginaCsv envia pagina y tamano', () => {
    expect(svc.urlVer('p-1', 'a-1')).toBe('/api/publico/publicaciones/p-1/archivos/a-1/descargar?disposicion=inline');
    svc.paginaCsv('p-1', 'a-1', 3, 100).subscribe();
    const r = http.expectOne((x) => x.url === '/api/publico/publicaciones/p-1/archivos/a-1/csv');
    expect(r.request.params.get('pagina')).toBe('3');
    expect(r.request.params.get('tamano')).toBe('100');
    r.flush({});
  });
});
