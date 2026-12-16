import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ProgresoPublicarAhora } from './progreso-publicar-ahora';
import { detallePrueba } from './publicacion-prueba';
import { PublicacionesAdminService, pasosPendientes } from './publicaciones-admin.service';

describe('PublicacionesAdminService', () => {
  let svc: PublicacionesAdminService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    svc = TestBed.inject(PublicacionesAdminService);
    http = TestBed.inject(HttpTestingController);
  });
  afterEach(() => http.verify());

  it('listar arma los filtros y omite los vacios', () => {
    svc.listar({ pagina: 2, tamano: 20, estado: 'draft', q: '  ', anioPeriodo: 2026 }).subscribe();
    const r = http.expectOne((x) => x.url === '/api/admin/publicaciones');
    expect(r.request.params.get('pagina')).toBe('2');
    expect(r.request.params.get('estado')).toBe('draft');
    expect(r.request.params.get('anioPeriodo')).toBe('2026');
    expect(r.request.params.has('q')).toBe(false);
    expect(r.request.params.has('moduloId')).toBe(false);
    r.flush({ items: [], total: 0, pagina: 2, tamano: 20 });
  });

  it('transicionar envia el token como versionEsperada y omite el motivo vacio', () => {
    svc.transicionar('p-1', 'aprobar', 9, '  ').subscribe();
    const r = http.expectOne('/api/admin/publicaciones/p-1/aprobar');
    expect(r.request.method).toBe('POST');
    expect(r.request.body).toEqual({ versionEsperada: 9 });
    r.flush(detallePrueba());
  });

  it('rechazar envia el motivo cuando existe', () => {
    svc.transicionar('p-1', 'rechazar', 3, 'Falta una columna').subscribe();
    expect(http.expectOne('/api/admin/publicaciones/p-1/rechazar').request.body).toEqual({ versionEsperada: 3, motivo: 'Falta una columna' });
  });

  it('actualizar usa PUT y nuevaVersion envia solo versionEsperada', () => {
    svc.nuevaVersion('p-1', 4).subscribe();
    const r = http.expectOne('/api/admin/publicaciones/p-1/nueva-version');
    expect(r.request.body).toEqual({ versionEsperada: 4 });
    r.flush(detallePrueba());
  });

  it('pasosPendientes segun el estado', () => {
    expect(pasosPendientes('draft')).toEqual(['enviar-revision', 'aprobar', 'publicar']);
    expect(pasosPendientes('in_review')).toEqual(['aprobar', 'publicar']);
    expect(pasosPendientes('approved')).toEqual(['publicar']);
    expect(pasosPendientes('published')).toEqual([]);
  });

  describe('publicarAhora', () => {
    it('encadena enviar, aprobar y publicar con el token de cada respuesta', () => {
      const eventos: ProgresoPublicarAhora[] = [];
      svc.publicarAhora(detallePrueba({ tokenConcurrencia: 5 })).subscribe((e) => eventos.push(e));

      const enviar = http.expectOne('/api/admin/publicaciones/p-1/enviar-revision');
      expect(enviar.request.body).toEqual({ versionEsperada: 5 });
      enviar.flush(detallePrueba({ estado: 'in_review', tokenConcurrencia: 6, versionActual: 1 }));

      const aprobar = http.expectOne('/api/admin/publicaciones/p-1/aprobar');
      expect(aprobar.request.body).toEqual({ versionEsperada: 6 });
      aprobar.flush(detallePrueba({ estado: 'approved', tokenConcurrencia: 11 }));

      const publicar = http.expectOne('/api/admin/publicaciones/p-1/publicar');
      expect(publicar.request.body).toEqual({ versionEsperada: 11 });
      publicar.flush(detallePrueba({ estado: 'published', tokenConcurrencia: 12, versionPublicada: 1 }));

      const ultimo = eventos[eventos.length - 1];
      expect(ultimo.fase).toBe('listo');
      expect(ultimo.detalle.estado).toBe('published');
      expect(eventos.filter((e) => e.fase === 'en-curso').map((e) => e.paso)).toEqual(['enviar-revision', 'aprobar', 'publicar']);
    });

    it('si falla un paso informa en que estado quedo y no sigue', () => {
      const eventos: ProgresoPublicarAhora[] = [];
      svc.publicarAhora(detallePrueba()).subscribe((e) => eventos.push(e));
      http.expectOne('/api/admin/publicaciones/p-1/enviar-revision').flush(detallePrueba({ estado: 'in_review', tokenConcurrencia: 6 }));
      http.expectOne('/api/admin/publicaciones/p-1/aprobar').flush(null, { status: 409, statusText: 'Conflict' });
      http.expectNone('/api/admin/publicaciones/p-1/publicar');
      const ultimo = eventos[eventos.length - 1];
      expect(ultimo.fase).toBe('fallo');
      expect(ultimo.paso).toBe('aprobar');
      expect(ultimo.detalle.estado).toBe('in_review');
    });

    it('desde aprobada solo publica', () => {
      const eventos: ProgresoPublicarAhora[] = [];
      svc.publicarAhora(detallePrueba({ estado: 'approved', tokenConcurrencia: 8 })).subscribe((e) => eventos.push(e));
      const r = http.expectOne('/api/admin/publicaciones/p-1/publicar');
      expect(r.request.body).toEqual({ versionEsperada: 8 });
      r.flush(detallePrueba({ estado: 'published', tokenConcurrencia: 9 }));
      expect(eventos[eventos.length - 1].fase).toBe('listo');
    });

    it('un estado sin pasos devuelve fallo sin llamar a la API', () => {
      const eventos: ProgresoPublicarAhora[] = [];
      svc.publicarAhora(detallePrueba({ estado: 'published' })).subscribe((e) => eventos.push(e));
      expect(eventos).toHaveLength(1);
      expect(eventos[0].fase).toBe('fallo');
    });
  });
});
