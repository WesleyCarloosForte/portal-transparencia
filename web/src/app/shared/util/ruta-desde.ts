export interface RutaDesde {
  ruta: string;
  queryParams: Record<string, string>;
}

const RUTAS_CONOCIDAS = /^\/(transparencia|nominas|noticias|transparencia\/[a-z0-9]+(-[a-z0-9]+)*)$/;

/**
 * Valida el parámetro "desde" de la ficha: solo rutas internas conocidas (transparencia, nóminas, noticias y secciones)
 * con sus filtros. Cualquier otra cosa (URL externas, "//", esquemas, barras invertidas, rutas desconocidas) devuelve null.
 */
export function rutaDesdeSegura(desde: string | null | undefined): RutaDesde | null {
  if (!desde || desde.length > 500 || !desde.startsWith('/') || desde.startsWith('//')) return null;
  if (/[\\\u0000-\u001f\s]/.test(desde) || desde.includes('#')) return null;
  const i = desde.indexOf('?');
  const ruta = i < 0 ? desde : desde.slice(0, i);
  if (!RUTAS_CONOCIDAS.test(ruta)) return null;
  const queryParams: Record<string, string> = {};
  if (i >= 0) new URLSearchParams(desde.slice(i + 1)).forEach((v, k) => { queryParams[k] = v; });
  return { ruta, queryParams };
}
