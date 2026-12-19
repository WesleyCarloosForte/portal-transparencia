import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { AuthService } from '../../../core/auth/auth.service';
import { PERMISOS } from '../../../core/auth/permisos';
import { errorInterceptor } from '../../../core/http/error.interceptor';
import { ContenidoAdmin } from '../../../shared/models/contenido-admin';
import { ContenidosPage } from './contenidos-page';

const base = (o: Partial<ContenidoAdmin>): ContenidoAdmin => ({
  id: 'c-1', clave: 'licencias', grupo: 'servicio', categoria: 'Trámites', titulo: 'Licencias', texto: 'Texto', enlace: null,
  pendienteConfirmacion: false, orden: 1, visible: true, tokenConcurrencia: 3, editadoEnUtc: '2026-12-01T00:00:00Z', editadoPor: 'u', ...o,
});
const LISTA = [base({}), base({ id: 'c-2', clave: 'intendente', grupo: 'autoridad', categoria: null, titulo: 'Intendente', pendienteConfirmacion: true, visible: false, tokenConcurrencia: 7 })];

function preparar(permisos: string[]): { fixture: ComponentFixture<ContenidosPage>; http: HttpTestingController } {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(withInterceptors([errorInterceptor])),
      provideHttpClientTesting(),
      { provide: AuthService, useValue: { tienePermiso: (p: string) => permisos.includes(p), limpiarSesion: () => undefined } },
    ],
  });
  const http = TestBed.inject(HttpTestingController);
  const fixture = TestBed.createComponent(ContenidosPage);
  fixture.detectChanges();
  http.expectOne((r) => r.url === '/api/admin/contenidos').flush(LISTA);
  fixture.detectChanges();
  return { fixture, http };
}
const el = (f: ComponentFixture<unknown>) => f.nativeElement as HTMLElement;
function escribir(f: ComponentFixture<unknown>, sel: string, valor: string): void {
  const i = el(f).querySelector<HTMLInputElement>(sel)!;
  i.value = valor;
  i.dispatchEvent(new Event('input'));
}
const enviar = (f: ComponentFixture<unknown>) => { el(f).querySelector('form')!.dispatchEvent(new Event('submit')); };

describe('ContenidosPage', () => {
  it('sin contenidos.escribir es solo lectura y muestra estados', () => {
    const { fixture } = preparar([PERMISOS.contenidosLeer]);
    expect(el(fixture).querySelector('form')).toBeNull();
    expect(el(fixture).querySelectorAll('button').length).toBe(0);
    expect(el(fixture).textContent).toContain('Pendiente de confirmación municipal');
    expect(el(fixture).textContent).toContain('Oculto');
  });

  it('crea generando la clave desde el título', () => {
    const { fixture, http } = preparar([PERMISOS.contenidosLeer, PERMISOS.contenidosEscribir]);
    escribir(fixture, '#c-titulo', 'Atención al Vecino');
    enviar(fixture);
    const post = http.expectOne((r) => r.method === 'POST' && r.url === '/api/admin/contenidos');
    expect(post.request.body.clave).toBe('atencion-al-vecino');
    expect(post.request.body.grupo).toBe('servicio');
    post.flush(base({}), { status: 201, statusText: 'Created' });
    http.expectOne((r) => r.method === 'GET' && r.url === '/api/admin/contenidos').flush(LISTA);
  });

  it('valida < > y enlace sin enviar', () => {
    const { fixture, http } = preparar([PERMISOS.contenidosEscribir]);
    escribir(fixture, '#c-titulo', 'Hola');
    escribir(fixture, '#c-texto', 'a <b> c');
    escribir(fixture, '#c-enlace', 'http://x.com');
    enviar(fixture);
    fixture.detectChanges();
    http.expectNone((r) => r.method === 'POST');
    expect(el(fixture).querySelector('#c-texto-error')?.textContent).toContain('< ni >');
    expect(el(fixture).querySelector('#c-enlace-error')).not.toBeNull();
  });

  it('edita enviando versionEsperada y sin clave ni grupo', () => {
    const { fixture, http } = preparar([PERMISOS.contenidosEscribir]);
    el(fixture).querySelector<HTMLButtonElement>('button[aria-label="Editar Licencias"]')!.click();
    fixture.detectChanges();
    escribir(fixture, '#c-titulo', 'Licencias de conducir');
    enviar(fixture);
    const put = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/admin/contenidos/c-1');
    expect(put.request.body.versionEsperada).toBe(3);
    expect(put.request.body.clave).toBeUndefined();
    expect(put.request.body.grupo).toBeUndefined();
    put.flush(base({}));
    http.expectOne((r) => r.method === 'GET' && r.url === '/api/admin/contenidos').flush(LISTA);
  });

  it('ante 409 avisa, conserva lo escrito y al recargar renueva la versión', () => {
    const { fixture, http } = preparar([PERMISOS.contenidosEscribir]);
    el(fixture).querySelector<HTMLButtonElement>('button[aria-label="Editar Licencias"]')!.click();
    fixture.detectChanges();
    escribir(fixture, '#c-titulo', 'Mi cambio');
    enviar(fixture);
    http.expectOne((r) => r.method === 'PUT').flush({ status: 409, codigo: 'version_desactualizada' }, { status: 409, statusText: 'Conflict' });
    fixture.detectChanges();
    expect(el(fixture).querySelector('#error-contenidos')?.textContent).toContain('Otra persona');
    expect(el(fixture).querySelector<HTMLInputElement>('#c-titulo')!.value).toBe('Mi cambio');
    el(fixture).querySelector<HTMLButtonElement>('#error-contenidos button')!.click();
    http.expectOne((r) => r.method === 'GET' && r.url === '/api/admin/contenidos').flush([base({ tokenConcurrencia: 4 }), LISTA[1]]);
    fixture.detectChanges();
    expect(el(fixture).querySelector<HTMLInputElement>('#c-titulo')!.value).toBe('Mi cambio');
    enviar(fixture);
    expect(http.expectOne((r) => r.method === 'PUT').request.body.versionEsperada).toBe(4);
  });

  it('oculta y muestra con el token vigente', () => {
    const { fixture, http } = preparar([PERMISOS.contenidosEscribir]);
    el(fixture).querySelector<HTMLButtonElement>('button[aria-label="Ocultar Licencias"]')!.click();
    const p = http.expectOne('/api/admin/contenidos/c-1/visibilidad');
    expect(p.request.body).toEqual({ visible: false, versionEsperada: 3 });
    p.flush(base({ visible: false }));
    http.expectOne((r) => r.method === 'GET' && r.url === '/api/admin/contenidos').flush(LISTA);
    fixture.detectChanges();
    el(fixture).querySelector<HTMLButtonElement>('button[aria-label="Mostrar Intendente"]')!.click();
    expect(http.expectOne('/api/admin/contenidos/c-2/visibilidad').request.body).toEqual({ visible: true, versionEsperada: 7 });
  });
});
