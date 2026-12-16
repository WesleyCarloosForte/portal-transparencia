/** Campos asumidos: el contrato del listado esta PENDIENTE (docs/PLAN_FASE_2.md seccion 4). Los opcionales pueden no llegar. */
export interface UsuarioListado {
  id: string;
  email: string;
  nombre: string;
  roles?: string[];
  activo?: boolean;
}
