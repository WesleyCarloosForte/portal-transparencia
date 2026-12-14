/** Campos asumidos del alta: contrato PENDIENTE (docs/PLAN_FASE_2.md seccion 4). */
export interface NuevoUsuario {
  email: string;
  nombre: string;
  password: string;
  roles: string[];
}
