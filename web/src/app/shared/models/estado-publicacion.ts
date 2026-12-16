export type EstadoPublicacion = 'draft' | 'in_review' | 'approved' | 'rejected' | 'published' | 'archived';

const ETIQUETAS: Record<EstadoPublicacion, string> = {
  draft: 'Borrador',
  in_review: 'En revisión',
  approved: 'Aprobada',
  rejected: 'Rechazada',
  published: 'Publicada',
  archived: 'Retirada',
};

export const ESTADOS: readonly EstadoPublicacion[] = ['draft', 'in_review', 'approved', 'rejected', 'published', 'archived'];

export function etiquetaEstado(estado: string): string {
  return ETIQUETAS[estado as EstadoPublicacion] ?? estado;
}
