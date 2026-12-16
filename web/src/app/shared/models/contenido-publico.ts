/** Texto institucional público. `GET /api/publico/contenidos?grupo=servicio|autoridad|ciudad|contacto`. */
export interface ContenidoPublico {
  clave: string;
  grupo: string;
  categoria: string | null;
  titulo: string;
  texto: string;
  enlace: string | null;
  pendienteConfirmacion: boolean;
  orden: number;
}
