/** Iconos propios del sitio público (trazo, cuadrícula 24x24). Cada valor es el atributo `d` de un único <path>. */
export const ICONOS_SITIO = {
  buscar: 'M11 4a7 7 0 1 0 0 14 7 7 0 0 0 0-14zM20 20l-4-4',
  menu: 'M4 7h16M4 12h16M4 17h16',
  cerrar: 'M6 6l12 12M18 6 6 18',
  externo: 'M14 4h6v6M20 4l-9 9M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5',
} as const;

export type NombreIconoSitio = keyof typeof ICONOS_SITIO;
