import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ArchivosAdminService } from './archivos-admin.service';
import { ProgresoSubida } from './progreso-subida';

describe('ArchivosAdminService', () => {
  let svc: ArchivosAdminService;
  let http: HttpTestingController;
  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    svc = TestBed.inject(ArchivosAdminService);
    http = TestBed.inject(HttpTestingController);
  });
  afterEach(() => http.verify());

  it('sube multipart con campo archivo, codificacion y confirmacion, y reporta progreso', () => {
    const emitidos: ProgresoSubida[] = [];
    const file = new File(['a;b\n1;2'], 'datos.csv', { type: 'text/csv' });
    svc.subir(file, { codificacion: 'windows-1252', confirmarCodificacion: true }).subscribe((p) => emitidos.push(p));
    const r = http.expectOne('/api/admin/archivos');
    const cuerpo = r.request.body as FormData;
    expect((cuerpo.get('archivo') as File).name).toBe('datos.csv');
    expect(cuerpo.get('codificacion')).toBe('windows-1252');
    expect(cuerpo.get('confirmarCodificacion')).toBe('true');
    expect(r.request.reportProgress).toBe(true);
    r.event({ type: 1, loaded: 50, total: 100 });
    r.flush({ id: 'a-1', sha256: 'x', nombreOriginal: 'datos.csv', mimeType: 'text/csv', tipoValidado: 'csv', tamanoBytes: 7, codificacion: 'windows-1252', scanStatus: 'no_escaneado', creadoEnUtc: '2026-01-01T00:00:00Z' });
    expect(emitidos[0]).toEqual({ porcentaje: 50, archivo: null });
    expect(emitidos[emitidos.length - 1].archivo?.id).toBe('a-1');
  });

  it('sin opciones no envia campos opcionales', () => {
    svc.subir(new File(['x'], 'a.pdf')).subscribe({ error: () => undefined });
    const r = http.expectOne('/api/admin/archivos');
    const cuerpo = r.request.body as FormData;
    expect(cuerpo.has('codificacion')).toBe(false);
    expect(cuerpo.has('confirmarCodificacion')).toBe(false);
    r.flush(null, { status: 413, statusText: 'Payload Too Large' });
  });

  it('vistaPrevia y urlDescarga usan las rutas del contrato', () => {
    svc.vistaPrevia('a-1').subscribe();
    http.expectOne('/api/admin/archivos/a-1/vista-previa').flush({});
    expect(svc.urlDescarga('p-1', 'a-1')).toBe('/api/admin/publicaciones/p-1/archivos/a-1/descargar');
  });
});
