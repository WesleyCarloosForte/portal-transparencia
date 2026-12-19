import { SECCION_NOTICIAS } from '../../features/home/portada-noticias';

/** Ruta pública de una sección: nóminas y noticias tienen página propia; el resto vive en /transparencia/:slug. */
export function rutaSeccion(slug: string | null | undefined): string {
  if (!slug) return '/transparencia';
  if (slug === 'nominas') return '/nominas';
  if (slug === SECCION_NOTICIAS) return '/noticias';
  return `/transparencia/${slug}`;
}
