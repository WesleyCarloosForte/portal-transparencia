export interface LoginRequest {
  email: string;
  password: string;
  codigoMfa?: string;
}
