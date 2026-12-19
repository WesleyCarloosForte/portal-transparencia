/** Cuerpo PUT /api/admin/redes-sociales. */
export interface ActualizarRedesSociales {
  facebookUrl: string | null;
  instagramUrl: string | null;
  instagramPostsUrls: string[];
  visibleEnInicio: boolean;
  versionEsperada: number;
}
