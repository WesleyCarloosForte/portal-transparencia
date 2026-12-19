const MESES = ['enero', 'febrero', 'marzo', 'abril', 'mayo', 'junio', 'julio', 'agosto', 'setiembre', 'octubre', 'noviembre', 'diciembre'];

/** Nombre del mes (1 a 12), siempre con la misma escritura. */
export function nombreMes(mes: number): string {
  return MESES[mes - 1] ?? '';
}

/**
 * Fecha original del documento para mostrar. Usa la fecha (yyyy-MM-dd) si viene; si no, solo el año del período;
 * si tampoco, "Fecha no informada". Nunca usa la fecha de carga al portal.
 */
export function fechaDocumentoTexto(fecha: string | null | undefined, anio: number | null | undefined): string {
  const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(fecha ?? '');
  if (m) {
    const mes = Number(m[2]);
    const dia = Number(m[3]);
    if (mes >= 1 && mes <= 12 && dia >= 1 && dia <= 31) return `${dia} de ${MESES[mes - 1]} de ${m[1]}`;
  }
  return anio ? String(anio) : 'Fecha no informada';
}
