const sinAcentos = (t: string): string => t.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase().replace(/\s+/g, ' ').trim();
const sinPrefijo = (t: string): string => t.replace(/^Transparencia\s+[–-]\s+/i, '');
const escapar = (t: string): string => t.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');

/**
 * Nombre corto de una fila dentro de su categoría y año. Solo acorta cuando el título es "<categoría> – <resto>" con la
 * categoría idéntica a la de la página (sin tildes ni mayúsculas) y le quita el año del bloque al final del resto.
 * En cualquier otro caso devuelve el título completo: ante la duda, el título completo nunca se pierde.
 */
export function nombreFila(titulo: string, seccion: string | null, anio: number | null): string {
  if (!seccion) return titulo;
  const i = titulo.lastIndexOf(' – ');
  if (i <= 0) return titulo;
  if (sinAcentos(sinPrefijo(titulo.slice(0, i))) !== sinAcentos(sinPrefijo(seccion))) return titulo;
  let cola = titulo.slice(i + 3).trim();
  if (anio !== null) cola = cola.replace(new RegExp(`\\s*\\b${escapar(String(anio))}$`), '').trim();
  return cola ? cola.charAt(0).toUpperCase() + cola.slice(1) : titulo;
}
