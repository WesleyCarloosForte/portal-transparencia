import { ArchivoPublico } from '../models/archivo-publico';
import { esImagen } from './es-imagen';

interface Partes {
  clave: string;
  /** 3 = original sin sufijo, 2 = "-scaled", 1 = miniatura "-ANCHOxALTO". */
  rango: number;
  area: number;
}

const SUFIJO_TAMANO = /-(\d+)x(\d+)$/i;
const SUFIJO_SCALED = /-scaled$/i;

function partes(nombre: string): Partes {
  const punto = nombre.lastIndexOf('.');
  let base = punto > 0 ? nombre.slice(0, punto) : nombre;
  let ext = punto > 0 ? nombre.slice(punto + 1).toLowerCase() : '';
  if (ext === 'jpeg') ext = 'jpg';
  let rango = 3;
  let area = 0;
  for (;;) {
    const t = SUFIJO_TAMANO.exec(base);
    if (t) {
      base = base.slice(0, t.index);
      rango = 1;
      area = Math.max(area, Number(t[1]) * Number(t[2]));
      continue;
    }
    if (SUFIJO_SCALED.test(base)) {
      base = base.replace(SUFIJO_SCALED, '');
      rango = Math.min(rango, 2);
      continue;
    }
    break;
  }
  return { clave: `${base.toLowerCase()}.${ext}`, rango, area };
}

function mejor(a: Partes, b: Partes): boolean {
  return b.rango > a.rango || (b.rango === a.rango && b.area > a.area);
}

/**
 * Quita de la lista las miniaturas y variantes que WordPress genera de una misma foto
 * (foto.jpg, foto-250x175.jpg, foto-scaled.jpg): deja una por grupo, la de mejor calidad
 * (original, luego "-scaled", luego la de mayor ANCHOxALTO). Solo toca imágenes; el resto pasa igual.
 * Una variante sin hermana se conserva, y "x-1.jpg" y "x.jpg" son dos fotos distintas. No modifica la lista original.
 */
export function imagenesSinMiniaturas(archivos: readonly ArchivoPublico[]): ArchivoPublico[] {
  const grupos = new Map<string, { pos: number; item: ArchivoPublico; p: Partes }>();
  archivos.forEach((a, pos) => {
    if (!esImagen(a)) return;
    const p = partes(a.nombre ?? '');
    const g = grupos.get(p.clave);
    if (!g) grupos.set(p.clave, { pos, item: a, p });
    else if (mejor(g.p, p)) {
      g.item = a;
      g.p = p;
    }
  });
  const resultado: ArchivoPublico[] = [];
  archivos.forEach((a, pos) => {
    if (!esImagen(a)) {
      resultado.push(a);
      return;
    }
    const g = grupos.get(partes(a.nombre ?? '').clave);
    if (g && g.pos === pos) resultado.push(g.item);
  });
  return resultado;
}
