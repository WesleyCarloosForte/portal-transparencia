/** Contrato de GET /api/admin/contenidos. `tokenConcurrencia` se devuelve como `versionEsperada` al editar. */
export interface ContenidoAdmin {
  id: string;
  clave: string;
  grupo: string;
  categoria: string | null;
  titulo: string;
  texto: string;
  enlace: string | null;
  pendienteConfirmacion: boolean;
  orden: number;
  visible: boolean;
  tokenConcurrencia: number;
  editadoEnUtc: string;
  editadoPor: string;
}
