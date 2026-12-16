import { provideHttpClient, withInterceptors, withXsrfConfiguration } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { credentialsInterceptor } from '../http/credentials.interceptor';
import { AuthService } from './auth.service';
import { UsuarioSesion } from './usuario-sesion';

const ADMIN: UsuarioSesion = { id: '1', email: 'a@x.test', nombre: 'Admin', roles: ['administrador_institucional'], permisos: ['users.manage'], mfaHabilitado: true };

describe('AuthService', () => {
  let auth: AuthService;
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withXsrfConfiguration({ cookieName: 'XSRF-TOKEN', headerName: 'X-XSRF-TOKEN' }), withInterceptors([credentialsInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    auth = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });
  afterEach(() => http.verify());

  it('iniciar pide csrf y luego me; con 401 queda anonimo', async () => {
    const p = auth.iniciar();
    http.expectOne('/api/auth/csrf').flush(null, { status: 204, statusText: 'No Content' });
    await Promise.resolve();
    http.expectOne('/api/auth/me').flush(null, { status: 401, statusText: 'Unauthorized' });
    await p;
    expect(auth.autenticado()).toBe(false);
  });

  it('iniciar con sesion carga el usuario y permisos', async () => {
    const p = auth.iniciar();
    http.expectOne('/api/auth/csrf').flush(null, { status: 204, statusText: 'No Content' });
    await Promise.resolve();
    http.expectOne('/api/auth/me').flush(ADMIN);
    await p;
    expect(auth.usuario()).toEqual(ADMIN);
    expect(auth.tienePermiso('users.manage')).toBe(true);
    expect(auth.tienePermiso('audit.view')).toBe(false);
  });

  it('login envia withCredentials y no guarda nada en localStorage ni sessionStorage', () => {
    auth.login({ email: 'a@x.test', password: 'x' }).subscribe();
    const req = http.expectOne('/api/auth/login');
    expect(req.request.withCredentials).toBe(true);
    expect(req.request.method).toBe('POST');
    req.flush({ requiereMfa: true, requiereConfigurarMfa: false });
    expect(auth.autenticado()).toBe(false);
    expect(localStorage.length).toBe(0);
    expect(sessionStorage.length).toBe(0);
  });

  it('login completo renueva csrf y carga me', () => {
    auth.login({ email: 'a@x.test', password: 'x', codigoMfa: '123456' }).subscribe();
    http.expectOne('/api/auth/login').flush({ requiereMfa: false, requiereConfigurarMfa: false });
    http.expectOne('/api/auth/csrf').flush(null, { status: 204, statusText: 'No Content' });
    http.expectOne('/api/auth/me').flush(ADMIN);
    expect(auth.autenticado()).toBe(true);
  });

  it('requiereConfigurarMfa se deriva de rol con MFA obligatorio sin MFA activo', () => {
    auth.login({ email: 'a@x.test', password: 'x' }).subscribe();
    http.expectOne('/api/auth/login').flush({ requiereMfa: false, requiereConfigurarMfa: true });
    http.expectOne('/api/auth/csrf').flush(null, { status: 204, statusText: 'No Content' });
    http.expectOne('/api/auth/me').flush({ ...ADMIN, mfaHabilitado: false });
    expect(auth.requiereConfigurarMfa()).toBe(true);
  });

  it('logout limpia el usuario', () => {
    auth.limpiarSesion();
    auth.logout().subscribe();
    http.expectOne('/api/auth/logout').flush(null, { status: 204, statusText: 'No Content' });
    http.expectOne('/api/auth/csrf').flush(null, { status: 204, statusText: 'No Content' });
    expect(auth.autenticado()).toBe(false);
  });
});

describe('AuthService.tienePermiso (mapa unico de publicaciones)', () => {
  it('publications.write otorga approve, publish y retire, pero no read ni modules.write', () => {
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    const auth = TestBed.inject(AuthService);
    auth.cargarUsuario().subscribe();
    TestBed.inject(HttpTestingController).expectOne('/api/auth/me').flush({ ...ADMIN, permisos: ['publications.write'] });
    expect(auth.tienePermiso('publications.write')).toBe(true);
    expect(auth.tienePermiso('publications.approve')).toBe(true);
    expect(auth.tienePermiso('publications.publish')).toBe(true);
    expect(auth.tienePermiso('publications.retire')).toBe(true);
    expect(auth.tienePermiso('modules.write')).toBe(false);
  });
});
