const ETIQUETAS: Record<string, string> = {
  nomina: 'Nómina',
  informe: 'Informe',
  informe_financiero: 'Informe financiero',
  rendicion_cuentas: 'Rendición de cuentas',
  resolucion: 'Resolución',
  ordenanza: 'Ordenanza',
  planilla: 'Planilla',
  constancia: 'Constancia',
  documento: 'Documento',
  institucional: 'Institucional',
  noticia: 'Noticia',
};

/** Etiqueta legible de un tipo de documento. Si no está en la lista, se arma desde el código ("plan_anual" -> "Plan anual"). */
export function etiquetaTipoDocumento(tipo: string | null | undefined): string {
  const t = (tipo ?? '').trim();
  if (!t) return 'Sin tipo informado';
  if (ETIQUETAS[t]) return ETIQUETAS[t];
  const texto = t.replace(/[_-]+/g, ' ').toLowerCase();
  return texto.charAt(0).toUpperCase() + texto.slice(1);
}
