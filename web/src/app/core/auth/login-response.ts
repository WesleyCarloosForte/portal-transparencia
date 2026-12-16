import { UsuarioSesion } from './usuario-sesion';

export interface LoginResponse {
  requiereMfa: boolean;
  requiereConfigurarMfa: boolean;
  /** El contrato no precisa su forma; se trata como parcial y se refresca con GET /api/auth/me. */
  usuario?: Partial<UsuarioSesion> | null;
}
