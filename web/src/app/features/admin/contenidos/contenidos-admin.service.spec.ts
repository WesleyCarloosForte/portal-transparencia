import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ContenidosAdminService } from './contenidos-admin.service';

describe('ContenidosAdminService', () => {
  let svc: ContenidosAdminService;
  let http: HttpTestingController;
  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    svc = TestBed.inject(ContenidosAdminService);
    http = TestBed.inject(HttpTestingController);
  });
  afterEach(() => http.verify());

  it('listar con grupo', () => {
    svc.listar('servicio').subscribe();
    const r = http.expectOne((x) => x.url === '/api/admin/contenidos');
    expect(r.request.params.get('grupo')).toBe('servicio');
    r.flush([]);
  });

  it('cambiarVisibilidad envía visible y versionEsperada', () => {
    svc.cambiarVisibilidad('c-1', false, 5).subscribe();
    const r = http.expectOne('/api/admin/contenidos/c-1/visibilidad');
    expect(r.request.method).toBe('POST');
    expect(r.request.body).toEqual({ visible: false, versionEsperada: 5 });
    r.flush({});
  });
});
