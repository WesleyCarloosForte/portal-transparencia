import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ModulosAdminService } from './modulos-admin.service';

describe('ModulosAdminService', () => {
  let svc: ModulosAdminService;
  let http: HttpTestingController;
  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    svc = TestBed.inject(ModulosAdminService);
    http = TestBed.inject(HttpTestingController);
  });
  afterEach(() => http.verify());

  it('listar pasa incluirInactivos', () => {
    svc.listar(true).subscribe();
    const r = http.expectOne((x) => x.url === '/api/admin/modulos');
    expect(r.request.params.get('incluirInactivos')).toBe('true');
    r.flush([]);
  });

  it('archivar envia el token como versionEsperada sin motivo', () => {
    svc.archivar('m-1', 4).subscribe();
    const r = http.expectOne('/api/admin/modulos/m-1/archivar');
    expect(r.request.body).toEqual({ versionEsperada: 4 });
    r.flush({});
  });
});
