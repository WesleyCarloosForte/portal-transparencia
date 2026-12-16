export interface UsuarioSesion {
  id: string;
  email: string;
  nombre: string;
  roles: string[];
  permisos: string[];
  mfaHabilitado: boolean;
}
