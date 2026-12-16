/** Contrato GET /api/publico/modulos. */
export interface ModuloPublico {
  id: string;
  parentId: string | null;
  slug: string;
  nombre: string;
  descripcion: string | null;
  orden: number;
}
