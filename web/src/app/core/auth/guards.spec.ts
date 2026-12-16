import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, Router, RouterStateSnapshot, UrlTree, provideRouter } from '@angular/router';
import { authGuard } from './auth.guard';
import { AuthService } from './auth.service';
import { permissionGuard } from './permission.guard';
import { UsuarioSesion } from './usuario-sesion';

function crear(usuario: UsuarioSesion | null, requiereMfa = false) {
  const u = signal(usuario);
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      {
        provide: AuthService,
        useValue: {
          autenticado: () => u() !== null,
          requiereConfigurarMfa: () => requiereMfa,
          tienePermiso: (p: string) => u()?.permisos.includes(p) ?? false,
        },
      },
    ],
  });
}
const estado = (url: string) => ({ url }) as RouterStateSnapshot;
const ruta = {} as ActivatedRouteSnapshot;
const base: UsuarioSesion = { id: '1', email: 'a@x.test', nombre: 'A', roles: [], permisos: ['audit.view'], mfaHabilitado: true };
const ejecutar = <T>(fn: () => T) => TestBed.runInInjectionContext(fn);

describe('authGuard', () => {
  it('anonimo va a /admin/ingresar con returnUrl', () => {
    crear(null);
    const r = ejecutar(() => authGuard(ruta, estado('/admin/usuarios'))) as UrlTree;
    expect(TestBed.inject(Router).serializeUrl(r)).toBe('/admin/ingresar?returnUrl=%2Fadmin%2Fusuarios');
  });
  it('autenticado pasa', () => {
    crear(base);
    expect(ejecutar(() => authGuard(ruta, estado('/admin')))).toBe(true);
  });
  it('rol con MFA pendiente solo accede a /admin/mfa', () => {
    crear(base, true);
    const r = ejecutar(() => authGuard(ruta, estado('/admin/usuarios'))) as UrlTree;
    expect(TestBed.inject(Router).serializeUrl(r)).toBe('/admin/mfa');
    expect(ejecutar(() => authGuard(ruta, estado('/admin/mfa')))).toBe(true);
  });
});

describe('permissionGuard', () => {
  it('permite con el permiso', () => {
    crear(base);
    expect(ejecutar(() => permissionGuard('audit.view')(ruta, estado('/admin/auditoria')))).toBe(true);
  });
  it('sin el permiso redirige a acceso denegado', () => {
    crear(base);
    const r = ejecutar(() => permissionGuard('users.manage')(ruta, estado('/admin/usuarios'))) as UrlTree;
    expect(TestBed.inject(Router).serializeUrl(r)).toBe('/admin/acceso-denegado');
  });
  it('anonimo va al login', () => {
    crear(null);
    const r = ejecutar(() => permissionGuard('users.manage')(ruta, estado('/admin/usuarios'))) as UrlTree;
    expect(TestBed.inject(Router).serializeUrl(r)).toBe('/admin/ingresar');
  });
});

describe('permisos de Fase 3', () => {
  it('permissionGuard exige publications.read para las pantallas de nominas', () => {
    crear({ ...base, permisos: ['modules.read'] });
    const r = ejecutar(() => permissionGuard('publications.read')(ruta, estado('/admin/publicaciones'))) as UrlTree;
    expect(TestBed.inject(Router).serializeUrl(r)).toBe('/admin/acceso-denegado');
  });
});
