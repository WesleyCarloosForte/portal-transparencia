/** Secciones del sitio público: las usan la cabecera y el pie para que los enlaces sean siempre los mismos. */
export const MENU_PUBLICO = [
  { texto: 'Inicio', ruta: '/', exacto: true },
  { texto: 'Servicios', ruta: '/servicios', exacto: false },
  { texto: 'Noticias', ruta: '/noticias', exacto: false },
  { texto: 'Autoridades', ruta: '/autoridades', exacto: false },
  { texto: 'Transparencia', ruta: '/transparencia', exacto: false },
  { texto: 'Contacto', ruta: '/contacto', exacto: false },
] as const;
