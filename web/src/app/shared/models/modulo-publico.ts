/** Contrato GET /api/publico/modulos (lista plana). */
export interface ModuloPublico {
  id: string;
  parentId: string | null;
  slug: string;
  nombre: string;
  descripcion: string | null;
  orden: number;
  /** Documentos publicados del módulo y de sus descendientes. Una API anterior puede no enviarlo. */
  totalPublicaciones?: number;
}
