/** Contrato GET /api/admin/modulos. `tokenConcurrencia` es el valor que se devuelve como `versionEsperada`. */
export interface Modulo {
  id: string;
  parentId: string | null;
  slug: string;
  nombre: string;
  descripcion: string | null;
  orden: number;
  visible: boolean;
  activo: boolean;
  tokenConcurrencia: number;
}
