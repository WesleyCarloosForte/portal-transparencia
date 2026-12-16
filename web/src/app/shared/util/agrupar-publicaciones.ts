import { GrupoAnual } from '../models/grupo-anual';
import { PublicacionPublicaResumen } from '../models/publicacion-publica-resumen';
import { nombreMes } from './fecha-documento';

/**
 * Agrupa por año de período respetando el orden que entrega la API (no reordena). Los documentos sin año
 * quedan en un grupo con anio null, que la API ya entrega al final.
 */
export function agruparPorAnio(items: PublicacionPublicaResumen[]): GrupoAnual[] {
  const grupos: GrupoAnual[] = [];
  for (const p of items) {
    const anio = p.anioPeriodo ?? null;
    const ultimo = grupos[grupos.length - 1];
    if (ultimo && ultimo.anio === anio) ultimo.items.push(p);
    else grupos.push({ anio, items: [p] });
  }
  return grupos;
}

/** Texto corto del período dentro de su año: el mes en palabras si es mensual; si no, el período tal como se informó. */
export function periodoDentroDelAnio(p: PublicacionPublicaResumen): string {
  const n = p.numeroPeriodo;
  switch (p.tipoPeriodo) {
    case 'mensual':
      return n !== null && n >= 1 && n <= 12 ? nombreMes(n) : 'Mes no informado';
    case 'trimestral':
      return n !== null ? `Trimestre ${n}` : 'Trimestral';
    case 'cuatrimestral':
      return n !== null ? `Cuatrimestre ${n}` : 'Cuatrimestral';
    case 'semestral':
      return n !== null ? `Semestre ${n}` : 'Semestral';
    case 'anual':
      return 'Anual';
    default:
      return p.anioPeriodo === null ? 'Sin período informado' : 'Sin mes informado';
  }
}
