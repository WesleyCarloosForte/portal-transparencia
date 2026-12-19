/** Cuerpo de POST /api/admin/contenidos (con clave y grupo) y de PUT /api/admin/contenidos/{id} (con versionEsperada). */
export interface GuardarContenido {
  clave?: string;
  grupo?: string;
  categoria: string | null;
  titulo: string;
  texto: string | null;
  enlace: string | null;
  pendienteConfirmacion: boolean;
  orden: number;
  visible: boolean;
  versionEsperada?: number;
}
