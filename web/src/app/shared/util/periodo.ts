export type TipoPeriodo = 'mensual' | 'trimestral' | 'cuatrimestral' | 'semestral' | 'anual' | 'eventual';

export const TIPOS_PERIODO: readonly { valor: TipoPeriodo; etiqueta: string }[] = [
  { valor: 'mensual', etiqueta: 'Mensual' },
  { valor: 'trimestral', etiqueta: 'Trimestral' },
  { valor: 'cuatrimestral', etiqueta: 'Cuatrimestral' },
  { valor: 'semestral', etiqueta: 'Semestral' },
  { valor: 'anual', etiqueta: 'Anual' },
  { valor: 'eventual', etiqueta: 'Eventual' },
];

/** Cantidad de períodos por año. Anual y eventual no tienen tope (docs/PLAN_FASE_3.md, 1.2). */
const MAXIMO: Partial<Record<TipoPeriodo, number>> = { mensual: 12, trimestral: 4, cuatrimestral: 3, semestral: 2 };

const MESES = ['enero', 'febrero', 'marzo', 'abril', 'mayo', 'junio', 'julio', 'agosto', 'setiembre', 'octubre', 'noviembre', 'diciembre'];

export function maximoNumeroPeriodo(tipo: string | null | undefined): number | null {
  return (tipo && MAXIMO[tipo as TipoPeriodo]) || null;
}

/** Devuelve el mensaje de error del período o null si es válido. Los tres datos pueden faltar. */
export function validarPeriodo(tipo: string | null, anio: number | null, numero: number | null): string | null {
  if (anio !== null && (!Number.isInteger(anio) || anio < 1 || anio > 9999)) return 'El año debe ser un número entero válido.';
  if (numero !== null) {
    if (!Number.isInteger(numero) || numero < 1) return 'El número de período debe ser un entero mayor que cero.';
    const max = maximoNumeroPeriodo(tipo);
    if (max !== null && numero > max) return `Para un período ${tipo} el número va de 1 a ${max}.`;
  }
  return null;
}

/** Texto legible del período. Nunca infiere datos que no vienen. */
export function descripcionPeriodo(tipo: string | null, anio: number | null, numero: number | null): string {
  if (anio === null && numero === null) return tipo && tipo !== 'eventual' ? `Período ${tipo} (año y número no informados)` : 'Período no informado';
  const anioTxt = anio === null ? 'año no informado' : String(anio);
  if (numero === null) return anioTxt;
  switch (tipo) {
    case 'mensual':
      return numero >= 1 && numero <= 12 ? `${MESES[numero - 1]} de ${anioTxt}` : `Mes ${numero} de ${anioTxt}`;
    case 'trimestral':
      return `Trimestre ${numero} de ${anioTxt}`;
    case 'cuatrimestral':
      return `Cuatrimestre ${numero} de ${anioTxt}`;
    case 'semestral':
      return `Semestre ${numero} de ${anioTxt}`;
    default:
      return `Período ${numero} de ${anioTxt}`;
  }
}
