import { HttpClient, provideHttpClient, withInterceptors, withXsrfConfiguration } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { AuthService } from '../auth/auth.service';
import { credentialsInterceptor } from './credentials.interceptor';
import { errorInterceptor } from './error.interceptor';
import { mensajeDeError } from './mensaje-de-error';

describe('interceptores HTTP', () => {
  let http: HttpClient;
  let ctrl: HttpTestingController;
  let router: Router;
  let auth: AuthService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(
          withXsrfConfiguration({ cookieName: 'XSRF-TOKEN', headerName: 'X-XSRF-TOKEN' }),
          withInterceptors([credentialsInterceptor, errorInterceptor]),
        ),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    ctrl = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    auth = TestBed.inject(AuthService);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
  });
  afterEach(() => {
    document.cookie = 'XSRF-TOKEN=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/';
    ctrl.verify();
  });

  it('agrega withCredentials a /api y no a otros origenes', () => {
    http.get('/api/health').subscribe();
    expect(ctrl.expectOne('/api/health').request.withCredentials).toBe(true);
    http.get('https://otro.test/x').subscribe();
    expect(ctrl.expectOne('https://otro.test/x').request.withCredentials).toBe(false);
  });

  it('copia la cookie XSRF-TOKEN al header X-XSRF-TOKEN en mutaciones', () => {
    document.cookie = 'XSRF-TOKEN=abc123; path=/';
    http.post('/api/auth/logout', null).subscribe();
    expect(ctrl.expectOne('/api/auth/logout').request.headers.get('X-XSRF-TOKEN')).toBe('abc123');
  });

  it('401 en ruta protegida limpia sesion y redirige al login', () => {
    const limpiar = vi.spyOn(auth, 'limpiarSesion');
    http.get('/api/admin/usuarios').subscribe({ error: () => undefined });
    ctrl.expectOne('/api/admin/usuarios').flush(null, { status: 401, statusText: 'Unauthorized' });
    expect(limpiar).toHaveBeenCalled();
    expect(router.navigate).toHaveBeenCalledWith(['/admin/ingresar'], expect.anything());
  });

  it('401 en login no redirige (lo maneja el formulario)', () => {
    http.post('/api/auth/login', {}).subscribe({ error: () => undefined });
    ctrl.expectOne('/api/auth/login').flush(null, { status: 401, statusText: 'Unauthorized' });
    expect(router.navigate).not.toHaveBeenCalled();
  });

  it('403 lleva a acceso denegado', () => {
    http.get('/api/auditoria').subscribe({ error: () => undefined });
    ctrl.expectOne('/api/auditoria').flush(null, { status: 403, statusText: 'Forbidden' });
    expect(router.navigate).toHaveBeenCalledWith(['/admin/acceso-denegado']);
  });

  it('423 se propaga sin redireccion y se traduce a mensaje de bloqueo', () => {
    let err: unknown;
    http.post('/api/auth/login', {}).subscribe({ error: (e) => (err = e) });
    ctrl.expectOne('/api/auth/login').flush({ title: 'Locked' }, { status: 423, statusText: 'Locked' });
    expect(router.navigate).not.toHaveBeenCalled();
    expect(mensajeDeError(err)).toContain('bloqueada');
  });

  it('ProblemDetails con errores de validacion se resume en el mensaje', () => {
    let err: unknown;
    http.post('/api/admin/usuarios', {}).subscribe({ error: (e) => (err = e) });
    ctrl.expectOne('/api/admin/usuarios').flush({ title: 'x', errors: { password: ['Contraseña muy corta.'] } }, { status: 400, statusText: 'Bad Request' });
    expect(mensajeDeError(err)).toBe('Contraseña muy corta.');
  });
});
