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

  it('un archivo mayor de 200 MB se rechaza antes de subir', () => {
    const { fixture, http } = preparar(TODOS);
    const grande = new File(['x'], 'grande.pdf');
    Object.defineProperty(grande, 'size', { value: 201 * 1024 * 1024 });
    const input = html(fixture).querySelector<HTMLInputElement>('#s-archivo')!;
    Object.defineProperty(input, 'files', { value: [grande] });
    input.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    Array.from(html(fixture).querySelectorAll('button')).find((b) => b.textContent?.includes('Subir archivo'))!.click();
    fixture.detectChanges();
    http.expectNone('/api/admin/archivos');
    expect(html(fixture).querySelector('#error-publicacion')?.textContent).toContain('200 MB');
  });

  it('si subir CSV falla con codificacion_no_confirmada preselecciona windows-1252, muestra confirmacion y permite reintentar', () => {
    const { fixture, http } = preparar(TODOS);
    const csv = new File(['nombre;cargo\nJosé;Intendente'], 'nomina.csv', { type: 'text/csv' });
    const input = html(fixture).querySelector<HTMLInputElement>('#s-archivo')!;
    Object.defineProperty(input, 'files', { value: [csv] });
    input.dispatchEvent(new Event('change'));
    fixture.detectChanges();

    const btnSubir = () => Array.from(html(fixture).querySelectorAll('button')).find((b) => b.textContent?.includes('Subir archivo'))!;
    btnSubir().click();

    const r1 = http.expectOne('/api/admin/archivos');
    const fd1 = r1.request.body as FormData;
    expect(fd1.has('codificacion')).toBe(false);
    expect(fd1.has('confirmarCodificacion')).toBe(false);
    r1.flush({ status: 400, codigo: 'codificacion_no_confirmada', detail: 'Confirme Windows-1252.' }, { status: 400, statusText: 'Bad Request' });
    fixture.detectChanges();

    expect(html(fixture).querySelector('#error-publicacion')?.textContent).toContain('Windows-1252');
    expect((html(fixture).querySelector('#s-cod') as HTMLSelectElement).value).toBe('windows-1252');
    const chk = html(fixture).querySelector<HTMLInputElement>('#s-conf')!;
    expect(chk).not.toBeNull();
    expect(chk.checked).toBe(false);

    chk.checked = true;
    chk.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    btnSubir().click();

    const r2 = http.expectOne('/api/admin/archivos');
    const fd2 = r2.request.body as FormData;
    expect(fd2.get('codificacion')).toBe('windows-1252');
    expect(fd2.get('confirmarCodificacion')).toBe('true');
    r2.flush({
      id: 'a-win',
      sha256: 'abc',
      nombreOriginal: 'nomina.csv',
      mimeType: 'text/csv',
      tipoValidado: 'csv',
      tamanoBytes: 32,
      codificacion: 'windows-1252',
      scanStatus: 'no_escaneado',
      creadoEnUtc: '2026-01-01T00:00:00Z',
    });
    http.expectOne('/api/admin/archivos/a-win/vista-previa').flush({
      codificacion: 'windows-1252',
      separador: ';',
      encabezado: ['nombre', 'cargo'],
      filas: [['José', 'Intendente']],
      advertenciaFormulas: false,
      celdasConFormula: 0,
    });
    fixture.detectChanges();

    expect(html(fixture).querySelector('#rev-a-win')).not.toBeNull();
  });

  it('409 version_desactualizada muestra mensaje especifico y recargarConservando actualiza token y estado sin perder lo escrito', () => {
    const { fixture, http } = preparar(TODOS, 'p-1');
    http.expectOne('/api/admin/publicaciones/p-1').flush(detallePrueba({ tokenConcurrencia: 5, estado: 'draft' }));
    fixture.detectChanges();

    escribir(fixture, 'p-titulo', 'Nómina actualizada local');
    escribir(fixture, 'p-resumen', 'Resumen escrito por el usuario');
    (html(fixture).querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));

    const put1 = http.expectOne((x) => x.method === 'PUT');
    expect(put1.request.body.versionEsperada).toBe(5);
    put1.flush({ status: 409, codigo: 'version_desactualizada' }, { status: 409, statusText: 'Conflict' });
    fixture.detectChanges();

    expect(html(fixture).querySelector('#error-publicacion')?.textContent).toContain('Recargue la versión vigente sin perder lo que escribió');

    (html(fixture).querySelector('#error-publicacion button') as HTMLButtonElement).click();
    http.expectOne('/api/admin/publicaciones/p-1').flush(
      detallePrueba({ tokenConcurrencia: 11, estado: 'in_review', titulo: 'Título remoto', resumen: 'Resumen remoto' }),
    );
    fixture.detectChanges();

    expect((html(fixture).querySelector('#p-titulo') as HTMLInputElement).value).toBe('Nómina actualizada local');
    expect((html(fixture).querySelector('#p-resumen') as HTMLTextAreaElement).value).toBe('Resumen escrito por el usuario');
    expect(html(fixture).textContent).toContain('En revisión');
    expect((html(fixture).querySelector('#p-titulo') as HTMLInputElement).disabled).toBe(true);
  });

  // Regresión permanente: antes, guardar con un archivo elegido (sin pulsar "Subir archivo") lo descartaba en silencio.
  const elegir = (f: ComponentFixture<unknown>, archivo: File) => {
    const input = html(f).querySelector<HTMLInputElement>('#s-archivo')!;
    Object.defineProperty(input, 'files', { value: [archivo], configurable: true });
    input.dispatchEvent(new Event('change'));
    f.detectChanges();
  };
  const pulsar = (f: ComponentFixture<unknown>, texto: string) => Array.from(html(f).querySelectorAll('button')).find((b) => b.textContent?.trim() === texto)!.click();
  const PDF_SUBIDO = { id: 'a-1', sha256: 'abc', nombreOriginal: 'acta.pdf', mimeType: 'application/pdf', tipoValidado: 'pdf', tamanoBytes: 1, codificacion: null, scanStatus: 'no_escaneado', creadoEnUtc: '2026-01-01T00:00:00Z' };

  for (const boton of ['Guardar borrador', 'Enviar a revisión', 'Publicar ahora']) {
    it(`regresion: "${boton}" sube el archivo elegido y lo incluye en el guardado`, () => {
      const { fixture, http } = preparar(TODOS, 'p-1');
      http.expectOne('/api/admin/publicaciones/p-1').flush(detallePrueba());
      fixture.detectChanges();
      elegir(fixture, new File(['x'], 'acta.pdf'));
      pulsar(fixture, boton);
      fixture.detectChanges();
      http.expectNone((x) => x.method === 'PUT');
      expect(Array.from(html(fixture).querySelectorAll<HTMLButtonElement>('.barra-acciones button')).every((b) => b.disabled)).toBe(true);
      http.expectOne('/api/admin/archivos').flush(PDF_SUBIDO);
      const put = http.expectOne((x) => x.method === 'PUT');
      expect(put.request.body.archivos).toEqual([{ archivoId: 'a-1', orden: 1, etiqueta: null }]);
    });
  }

  it('regresion: si la subida del archivo elegido falla, no guarda ni envia y muestra el error', () => {
    const { fixture, http } = preparar(TODOS, 'p-1');
    http.expectOne('/api/admin/publicaciones/p-1').flush(detallePrueba());
    fixture.detectChanges();
    elegir(fixture, new File(['a;b'], 'nomina.csv'));
    pulsar(fixture, 'Enviar a revisión');
    http.expectOne('/api/admin/archivos').flush({ status: 400, codigo: 'codificacion_no_confirmada', detail: 'Confirme Windows-1252.' }, { status: 400, statusText: 'Bad Request' });
    fixture.detectChanges();
    http.expectNone((x) => x.method === 'PUT' || x.url.endsWith('/enviar-revision'));
    expect(html(fixture).querySelector('#error-publicacion')?.textContent).toContain('No se subió el archivo');
    expect(html(fixture).querySelector('#aviso-pendiente')).not.toBeNull();
  });

  it('regresion: no aprueba si quedaron adjuntos sin guardar y la ficha ya no es editable', () => {
    const { fixture, http } = preparar(TODOS, 'p-1');
    http.expectOne('/api/admin/publicaciones/p-1').flush(detallePrueba());
    fixture.detectChanges();
    elegir(fixture, new File(['x'], 'acta.pdf'));
    pulsar(fixture, 'Subir archivo');
    http.expectOne('/api/admin/archivos').flush(PDF_SUBIDO);
    fixture.detectChanges();
    expect(html(fixture).querySelector('#aviso-sin-guardar')).not.toBeNull();
    (html(fixture).querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    http.expectOne((x) => x.method === 'PUT').flush(null, { status: 409, statusText: 'Conflict' });
    fixture.detectChanges();
    (html(fixture).querySelector('#error-publicacion button') as HTMLButtonElement).click();
    http.expectOne('/api/admin/publicaciones/p-1').flush(detallePrueba({ estado: 'in_review', tokenConcurrencia: 9 }));
    fixture.detectChanges();
    pulsar(fixture, 'Aprobar');
    fixture.detectChanges();
    http.expectNone((x) => x.url.endsWith('/aprobar'));
    expect(html(fixture).querySelector('#error-publicacion')?.textContent).toContain('sin guardar');
  });
});
