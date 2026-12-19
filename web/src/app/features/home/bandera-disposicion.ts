import { DisposicionBandera } from './bandera-tela';

/** Ancho del paño (px) en teléfono: proporción oficial 0.55 más la caída máxima medida en 240 s simulados de la malla móvil (0.73 de ancho). */
export const EXTENSION_VERTICAL_MOVIL = 0.735;
/** Separación mínima, en px, entre la esquina más baja de la tela y el título, en todo momento. */
export const SEPARACION_TITULO = 24;
/** Caída vertical máxima del paño en tableta (malla de escritorio, 0.78 medido) con holgura. */
export const EXTENSION_VERTICAL_TABLETA = 0.8;

/**
 * Teléfono (<40rem): paño de ~53% del ancho de pantalla, hacia la derecha de la zona de foto, con aire arriba y a la derecha,
 * siempre por encima del título. `banda` es la distancia desde el borde superior del hero hasta el título.
 */
export function disposicionTelefono(ancho: number, banda: number): DisposicionBandera {
  const panoSuperior = 18;
  const panoAncho = Math.max(100, Math.min(0.535 * ancho, (banda - SEPARACION_TITULO - panoSuperior) / EXTENSION_VERTICAL_MOVIL));
  const mastilX = Math.max(16, ancho - 1.02 * panoAncho - 22);
  const fondoPano = panoSuperior + 0.55 * panoAncho;
  return { mastilX, panoSuperior, panoAncho, mastilAncho: 4, fundidoIni: fondoPano + 2, fundidoFin: Math.max(fondoPano + 12, banda - 12) };
}

/** Tableta (40-60rem): paño de ~40% del ancho, hacia la derecha, por encima del título. */
export function disposicionTableta(ancho: number, banda: number): DisposicionBandera {
  const panoSuperior = 20;
  const panoAncho = Math.max(120, Math.min(0.4 * ancho, (banda - SEPARACION_TITULO - panoSuperior) / EXTENSION_VERTICAL_TABLETA));
  const mastilX = Math.max(24, ancho - 1.02 * panoAncho - 0.06 * ancho);
  const fondoPano = panoSuperior + 0.55 * panoAncho;
  return { mastilX, panoSuperior, panoAncho, mastilAncho: 5, fundidoIni: fondoPano + 4, fundidoFin: Math.max(fondoPano + 24, banda - 12) };
}
