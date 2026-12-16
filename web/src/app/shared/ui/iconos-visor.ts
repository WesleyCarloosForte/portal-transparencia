/** Iconos propios (trazo, cuadrícula 24x24). Sin librerías de iconos. Cada valor es el atributo `d` de un único <path>. */
export const ICONOS_VISOR = {
  ver: 'M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12zM12 9.5a2.5 2.5 0 1 0 0 5 2.5 2.5 0 0 0 0-5z',
  descargar: 'M12 3v12m0 0-4-4m4 4 4-4M4 17v3h16v-3' /* flecha hacia abajo con bandeja */,
  cerrar: 'M6 6l12 12M18 6 6 18',
  mas: 'M11 4a7 7 0 1 0 0 14 7 7 0 0 0 0-14zM20 20l-4-4M8.5 11h5M11 8.5v5',
  menos: 'M11 4a7 7 0 1 0 0 14 7 7 0 0 0 0-14zM20 20l-4-4M8.5 11h5',
  anterior: 'M15 5l-7 7 7 7',
  siguiente: 'M9 5l7 7-7 7',
  ajustar: 'M4 9V4h5M20 9V4h-5M4 15v5h5M20 15v5h-5',
} as const;

export type NombreIcono = keyof typeof ICONOS_VISOR;
