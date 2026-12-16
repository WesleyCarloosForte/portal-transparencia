import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, firstValueFrom, of } from 'rxjs';
import { catchError, map, switchMap, tap } from 'rxjs/operators';
import { API_BASE } from '../http/api-config';
import { LoginRequest } from './login-request';
import { LoginResponse } from './login-response';
import { MfaConfiguracion } from './mfa-configuracion';
import { ROLES_CON_MFA_OBLIGATORIO, permisosEfectivos } from './permisos';
import { UsuarioSesion } from './usuario-sesion';

/** Estado de sesion en memoria (signals). La sesion real vive en una cookie HttpOnly del servidor. */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);

  private readonly _usuario = signal<UsuarioSesion | null>(null);
  readonly usuario = this._usuario.asReadonly();
  readonly autenticado = computed(() => this._usuario() !== null);
  /** Rol con MFA obligatorio que todavia no lo activo: solo puede ir a configurar MFA. */
  readonly requiereConfigurarMfa = computed(() => {
    const u = this._usuario();
    return !!u && !u.mfaHabilitado && u.roles.some((r) => ROLES_CON_MFA_OBLIGATORIO.includes(r));
  });

  /** Inicializacion de la app: obtiene la cookie XSRF y, si hay sesion, el usuario. Nunca falla. */
  iniciar(): Promise<void> {
    return firstValueFrom(
      this.obtenerCsrf().pipe(
        switchMap(() => this.cargarUsuario()),
        map(() => undefined),
      ),
    );
  }

  obtenerCsrf(): Observable<void> {
    return this.http.get<void>(`${API_BASE}/auth/csrf`).pipe(catchError(() => of(undefined)));
  }

  cargarUsuario(): Observable<UsuarioSesion | null> {
    return this.http.get<UsuarioSesion>(`${API_BASE}/auth/me`).pipe(
      catchError(() => of(null)),
      tap((u) => this._usuario.set(u)),
    );
  }

  login(req: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${API_BASE}/auth/login`, req).pipe(
      // Tras autenticar, el token antiforgery cambia: se renueva y se trae el usuario completo.
      switchMap((resp) =>
        resp.requiereMfa
          ? of(resp)
          : this.obtenerCsrf().pipe(
              switchMap(() => this.cargarUsuario()),
              map(() => resp),
            ),
      ),
    );
  }

  logout(): Observable<void> {
    return this.http.post<void>(`${API_BASE}/auth/logout`, null).pipe(
      tap(() => this.limpiarSesion()),
      switchMap(() => this.obtenerCsrf()),
    );
  }

  configurarMfa(): Observable<MfaConfiguracion> {
    return this.http.post<MfaConfiguracion>(`${API_BASE}/auth/mfa/configurar`, null);
  }

  activarMfa(codigo: string): Observable<UsuarioSesion | null> {
    return this.http.post<void>(`${API_BASE}/auth/mfa/activar`, { codigo }).pipe(switchMap(() => this.cargarUsuario()));
  }

  limpiarSesion(): void {
    this._usuario.set(null);
  }

  tienePermiso(permiso: string): boolean {
    const u = this._usuario();
    return u ? permisosEfectivos(u.permisos).has(permiso) : false;
  }
}
