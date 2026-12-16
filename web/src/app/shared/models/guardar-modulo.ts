/** Cuerpo de POST /api/admin/modulos (sin versionEsperada) y de PUT /api/admin/modulos/{id} (con versionEsperada). */
export interface GuardarModulo {
  parentId: string | null;
  slug: string | null;
  nombre: string;
  descripcion: string | null;
  orden: number;
  visible: boolean;
  versionEsperada?: number;
}
