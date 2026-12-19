/** Contrato GET /api/publico/redes-sociales y GET/PUT /api/admin/redes-sociales. */
export interface RedesSociales {
  facebookUrl: string | null;
  instagramUrl: string | null;
  instagramPostsUrls: string[];
  visibleEnInicio: boolean;
  version: number;
}
