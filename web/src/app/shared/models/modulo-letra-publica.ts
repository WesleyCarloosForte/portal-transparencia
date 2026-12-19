/** Contrato de letra/inciso de un módulo de ley en GET /api/publico/modulos/{slug}. */
export interface ModuloLetraPublica {
  id: string;
  letra: string;
  titulo: string;
  orden: number;
  totalPublicaciones: number;
}
