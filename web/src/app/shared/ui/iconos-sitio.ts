/** Iconos propios del sitio público (trazo, cuadrícula 24x24). Cada valor es el atributo `d` de un único <path>. */
export const ICONOS_SITIO = {
  buscar: 'M11 4a7 7 0 1 0 0 14 7 7 0 0 0 0-14zM20 20l-4-4',
  menu: 'M4 7h16M4 12h16M4 17h16',
  cerrar: 'M6 6l12 12M18 6 6 18',
  externo: 'M14 4h6v6M20 4l-9 9M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5',
  abajo: 'M6 9l6 6 6-6',
  flecha: 'M5 12h14M13 6l6 6-6 6',
  servicios: 'M8 4h8l4 4v12a1 1 0 0 1-1 1H8a1 1 0 0 1-1-1V5a1 1 0 0 1 1-1zM16 4v4h4M10 13h6M10 17h6',
  transparencia: 'M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12zM12 9a3 3 0 1 0 0 6 3 3 0 0 0 0-6z',
  autoridades: 'M9 11a3 3 0 1 0 0-6 3 3 0 0 0 0 6zM3 20v-1a5 5 0 0 1 5-5h2a5 5 0 0 1 5 5v1M16 5.5a3 3 0 0 1 0 5.5M18 14.5a5 5 0 0 1 3 4.5v1',
  contacto: 'M4 6h16a1 1 0 0 1 1 1v10a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1zM3 7l9 7 9-7',
  inmueble: 'M3 11l9-7 9 7M5 10v10h14V10M10 20v-5h4v5',
  comercio: 'M4 9l1-5h14l1 5M4 9a2.5 2.5 0 0 0 5 0 2.5 2.5 0 0 0 6 0 2.5 2.5 0 0 0 5 0M5 12v8h14v-8M10 20v-4h4v4',
  vehiculo: 'M5 16V11l2-5h10l2 5v5M3 16h18M7 19v-3M17 19v-3M7 12h10',
  obras: 'M3 20h18M5 20v-6h5v6M10 20V8l7-4v16M14 10h.01M14 14h.01',
  consultas: 'M4 5h16a1 1 0 0 1 1 1v9a1 1 0 0 1-1 1h-8l-5 4v-4H4a1 1 0 0 1-1-1V6a1 1 0 0 1 1-1zM8 10h8',
  documentos: 'M6 3h9l4 4v14H6zM14 3v5h5M9 13h7M9 17h7',
  intendencia: 'M3 9l9-5 9 5M5 9v9M9 9v9M15 9v9M19 9v9M3 21h18',
  junta: 'M12 4v16M6 20h12M12 7l-6 1-3 6a3 3 0 0 0 6 0L6 8M12 7l6 1 3 6a3 3 0 0 1-6 0l3-6',
  generico: 'M12 3l2.5 5.5L20 9l-4 4 1 6-5-3-5 3 1-6-4-4 5.5-.5z',
  nominas: 'M4 5h16v14H4zM4 10h16M9 10v9M13 14h4',
  presupuesto: 'M4 20V10M10 20V4M16 20v-8M22 20H2',
  rendicion: 'M5 4h10l4 4v12H5zM15 4v4h4M8 16l2.5 2.5L16 13',
} as const;

export type NombreIconoSitio = keyof typeof ICONOS_SITIO;
