import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { AuthService } from '../../../core/auth/auth.service';
import { PERMISOS } from '../../../core/auth/permisos';
import { errorInterceptor } from '../../../core/http/error.interceptor';
import { Modulo } from '../../../shared/models/modulo';
import { ModulosPage } from './modulos-page';

const MODULOS_BASE: Modulo[] = [
  { id: 'm-1', parentId: null, slug: 'nominas', nombre: 'Nóminas', descripcion: null, orden: 1, visible: true, activo: true, tokenConcurrencia: 3 },
  { id: 'm-2', parentId: null, slug: 'personal', nombre: 'Personal', descripcion: null, orden: 2, visible: true, activo: true, tokenConcurrencia: 4 },
];

function preparar(): { fixture: ComponentFixture<ModulosPage>; http: HttpTestingController } {
  TestBed.configureTestingModule({
    providers: [
      provideHttpClient(withInterceptors([errorInterceptor])),
      provideHttpClientTesting(),
      {
        provide: AuthService,
        useValue: { tienePermiso: (p: string) => p === PERMISOS.modulosEscribir || p === PERMISOS.modulosLeer, limpiarSesion: () => undefined },
      },
    ],
  });
  const http = TestBed.inject(HttpTestingController);
  const fixture = TestBed.createComponent(ModulosPage);
  fixture.detectChanges();
  http.expectOne((r) => r.url === '/api/admin/modulos').flush(MODULOS_BASE);
  fixture.detectChanges();
  return { fixture, http };
}

const html = (f: ComponentFixture<unknown>) => f.nativeElement as HTMLElement;

describe('ModulosPage', () => {
  it('muestra los mensajes especificos de 409 (slug_duplicado, ciclo_modulos, ya_archivado, version_desactualizada)', () => {
    const { fixture, http } = preparar();

    const casos: [string, string][] = [
      ['slug_duplicado', 'identificador'],
      ['ciclo_modulos', 'ciclo'],
      ['ya_archivado', 'ya fue archivado'],
      ['version_desactualizada', 'Recargue la versión vigente'],
    ];

    for (const [codigo, texto] of casos) {
      const btnEditar = html(fixture).querySelectorAll<HTMLButtonElement>('table button')[0];
      btnEditar.click();
      fixture.detectChanges();
      (html(fixture).querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
      const put = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/admin/modulos/m-1');
      put.flush({ status: 409, codigo }, { status: 409, statusText: 'Conflict' });
      fixture.detectChanges();
      expect(html(fixture).querySelector('#error-modulos')?.textContent).toContain(texto);
    }
  });

  it('tras 409 version_desactualizada al recargar actualiza tokenConcurrencia manteniendo lo escrito', () => {
    const { fixture, http } = preparar();
    html(fixture).querySelectorAll<HTMLButtonElement>('table button')[0].click();
    fixture.detectChanges();

    const nombre = html(fixture).querySelector<HTMLInputElement>('#m-nombre')!;
    nombre.value = 'Nóminas editado';
    nombre.dispatchEvent(new Event('input'));

    (html(fixture).querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    const put1 = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/admin/modulos/m-1');
    expect(put1.request.body.versionEsperada).toBe(3);
    put1.flush({ status: 409, codigo: 'version_desactualizada' }, { status: 409, statusText: 'Conflict' });
    fixture.detectChanges();

    (html(fixture).querySelector('#error-modulos button') as HTMLButtonElement).click();
    http.expectOne((r) => r.method === 'GET' && r.url === '/api/admin/modulos').flush([
      { ...MODULOS_BASE[0], nombre: 'Nóminas de otro', tokenConcurrencia: 8 },
      MODULOS_BASE[1],
    ]);
    fixture.detectChanges();

    expect(html(fixture).querySelector<HTMLInputElement>('#m-nombre')!.value).toBe('Nóminas editado');
    (html(fixture).querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    const put2 = http.expectOne((r) => r.method === 'PUT' && r.url === '/api/admin/modulos/m-1');
    expect(put2.request.body.versionEsperada).toBe(8);
    expect(put2.request.body.nombre).toBe('Nóminas editado');
    put2.flush({ ...MODULOS_BASE[0], nombre: 'Nóminas editado', tokenConcurrencia: 9 });
    http.expectOne((r) => r.method === 'GET' && r.url === '/api/admin/modulos').flush([]);
  });
});
