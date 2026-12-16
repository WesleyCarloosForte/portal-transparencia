import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { errorInterceptor } from '../../../core/http/error.interceptor';
import { PublicacionFormPage } from './publicacion-form-page';
import { detallePrueba } from './publicacion-prueba';

const MODULOS = [{ id: 'm-1', parentId: null, slug: 'nominas', nombre: 'Nóminas', descripcion: null, orden: 1, visible: true, activo: true, tokenConcurrencia: 1 }];

function preparar(permisos: string[], id?: string): { fixture: ComponentFixture<PublicacionFormPage>; http: HttpTestingController; router: Router } {
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      provideHttpClient(withInterceptors([errorInterceptor])),
      provideHttpClientTesting(),
      { provide: AuthService, useValue: { tienePermiso: (p: string) => permisos.includes(p), limpiarSesion: () => undefined } },
    ],
  });
  const router = TestBed.inject(Router);
  vi.spyOn(router, 'navigate').mockResolvedValue(true);
  const http = TestBed.inject(HttpTestingController);
  const fixture = TestBed.createComponent(PublicacionFormPage);
  if (id) fixture.componentRef.setInput('id', id);
  fixture.detectChanges();
  http.expectOne((r) => r.url === '/api/admin/modulos').flush(MODULOS);
  return { fixture, http, router };
}

const TODOS = ['publications.read', 'publications.write', 'publications.approve', 'publications.publish', 'publications.retire'];
const html = (f: ComponentFixture<unknown>) => f.nativeElement as HTMLElement;
const escribir = (f: ComponentFixture<unknown>, id: string, valor: string) => {
  const el = html(f).querySelector<HTMLInputElement>('#' + id)!;
  el.value = valor;
  el.dispatchEvent(new Event('input'));
};

describe('PublicacionFormPage', () => {
  it('una ficha nueva preselecciona el modulo nominas y no infiere el anio de la fecha', () => {
    const { fixture, http } = preparar(TODOS);
    fixture.detectChanges();
    expect((html(fixture).querySelector('#mod-m-1') as HTMLInputElement).checked).toBe(true);
    escribir(fixture, 'p-titulo', 'Nómina de enero');
    escribir(fixture, 'p-fecha', '2026-01-31');
    fixture.detectChanges();
    expect(html(fixture).textContent).toContain('No se indicó el año ni el número de período');
    (html(fixture).querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    const r = http.expectOne((x) => x.method === 'POST' && x.url === '/api/admin/publicaciones');
    expect(r.request.body.anioPeriodo).toBeNull();
    expect(r.request.body.numeroPeriodo).toBeNull();
    expect(r.request.body.fechaDocumento).toBe('2026-01-31');
    expect(r.request.body.versionEsperada).toBeNull();
    expect(r.request.body.modulosIds).toEqual(['m-1']);
  });

  it('sin titulo no llama a la API y muestra el error del campo', () => {
    const { fixture, http } = preparar(TODOS);
    (html(fixture).querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    fixture.detectChanges();
    http.expectNone((x) => x.method === 'POST');
    expect(html(fixture).textContent).toContain('Ingrese el título');
  });

  it('un 409 al guardar muestra el aviso y conserva lo escrito; recargar actualiza el token sin pisar el texto', () => {
    const { fixture, http } = preparar(TODOS, 'p-1');
    http.expectOne('/api/admin/publicaciones/p-1').flush(detallePrueba({ tokenConcurrencia: 5 }));
    fixture.detectChanges();
    escribir(fixture, 'p-titulo', 'Titulo editado por mi');
    (html(fixture).querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    const put = http.expectOne((x) => x.method === 'PUT');
    expect(put.request.body.versionEsperada).toBe(5);
    put.flush(null, { status: 409, statusText: 'Conflict' });
    fixture.detectChanges();
    expect(html(fixture).querySelector('#error-publicacion')?.textContent).toContain('Alguien modificó');
    expect((html(fixture).querySelector('#p-titulo') as HTMLInputElement).value).toBe('Titulo editado por mi');

    (html(fixture).querySelector('#error-publicacion button') as HTMLButtonElement).click();
    http.expectOne('/api/admin/publicaciones/p-1').flush(detallePrueba({ tokenConcurrencia: 9, titulo: 'Titulo de otra persona' }));
    fixture.detectChanges();
    expect((html(fixture).querySelector('#p-titulo') as HTMLInputElement).value).toBe('Titulo editado por mi');
    (html(fixture).querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    expect(http.expectOne((x) => x.method === 'PUT').request.body.versionEsperada).toBe(9);
  });

  it('un 403 no saca al usuario del formulario', () => {
    const { fixture, http, router } = preparar(TODOS, 'p-1');
    http.expectOne('/api/admin/publicaciones/p-1').flush(detallePrueba());
    fixture.detectChanges();
    (html(fixture).querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    http.expectOne((x) => x.method === 'PUT').flush(null, { status: 403, statusText: 'Forbidden' });
    fixture.detectChanges();
    expect(router.navigate).not.toHaveBeenCalled();
    expect(html(fixture).querySelector('#p-titulo')).not.toBeNull();
    expect(html(fixture).textContent).toContain('No tiene permiso');
  });

  it('Publicar ahora: encadena y, ante un error en aprobar, informa el estado en que quedo', () => {
    const { fixture, http } = preparar(TODOS, 'p-1');
    http.expectOne('/api/admin/publicaciones/p-1').flush(detallePrueba({ tokenConcurrencia: 5 }));
    fixture.detectChanges();
    Array.from(html(fixture).querySelectorAll('button')).find((b) => b.textContent?.includes('Publicar ahora'))!.click();
    http.expectOne((x) => x.method === 'PUT').flush(detallePrueba({ tokenConcurrencia: 6 }));
    http.expectOne('/api/admin/publicaciones/p-1/enviar-revision').flush(detallePrueba({ estado: 'in_review', tokenConcurrencia: 7 }));
    const aprobar = http.expectOne('/api/admin/publicaciones/p-1/aprobar');
    expect(aprobar.request.body).toEqual({ versionEsperada: 7 });
    aprobar.flush(null, { status: 409, statusText: 'Conflict' });
    fixture.detectChanges();
    const texto = html(fixture).querySelector('#error-publicacion')?.textContent ?? '';
    expect(texto).toContain('No se pudo aprobar');
    expect(texto).toContain('En revisión');
  });

  it('quien no puede aprobar ni publicar no ve Publicar ahora', () => {
    const { fixture, http } = preparar(['publications.read'], 'p-1');
    http.expectOne('/api/admin/publicaciones/p-1').flush(detallePrueba());
    fixture.detectChanges();
    expect(html(fixture).textContent).not.toContain('Publicar ahora');
    expect(html(fixture).textContent).not.toContain('Guardar borrador');
  });

  it('Retirar pide confirmacion y no pide motivo', () => {
    const { fixture, http } = preparar(TODOS, 'p-1');
    http.expectOne('/api/admin/publicaciones/p-1').flush(detallePrueba({ estado: 'published', versionPublicada: 1, tokenConcurrencia: 12 }));
    fixture.detectChanges();
    Array.from(html(fixture).querySelectorAll('button')).find((b) => b.textContent?.trim() === 'Retirar')!.click();
    fixture.detectChanges();
    expect(html(fixture).textContent).toContain('¿Retirar esta publicación?');
    expect(html(fixture).querySelector('#d-retiro')).not.toBeNull();
    Array.from(html(fixture).querySelectorAll('button')).find((b) => b.textContent?.includes('Sí, retirar'))!.click();
    const r = http.expectOne('/api/admin/publicaciones/p-1/archivar');
    expect(r.request.body).toEqual({ versionEsperada: 12 });
  });

  it('un archivo mayor de 25 MB se rechaza antes de subir', () => {
    const { fixture, http } = preparar(TODOS);
    const grande = new File([new ArrayBuffer(26 * 1024 * 1024)], 'grande.pdf');
    const input = html(fixture).querySelector<HTMLInputElement>('#s-archivo')!;
    Object.defineProperty(input, 'files', { value: [grande] });
    input.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    Array.from(html(fixture).querySelectorAll('button')).find((b) => b.textContent?.includes('Subir archivo'))!.click();
    fixture.detectChanges();
    http.expectNone('/api/admin/archivos');
    expect(html(fixture).querySelector('#error-publicacion')?.textContent).toContain('25 MB');
  });
});
