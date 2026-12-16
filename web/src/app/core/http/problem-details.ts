/** Cuerpo de error RFC 9457 / ProblemDetails devuelto por la API. */
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  codigo?: string;
  extensions?: Record<string, unknown>;
  errors?: Record<string, string[]>;
}
