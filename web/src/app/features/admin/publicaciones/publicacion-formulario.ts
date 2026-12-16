import { ArchivoAdjuntoRequest } from '../../../shared/models/archivo-adjunto-request';
import { GuardarPublicacion } from '../../../shared/models/guardar-publicacion';

/** Valores crudos del formulario (los campos numéricos vienen como texto o número según el input). */
export interface ValoresFormularioPublicacion {
  titulo: string;
  resumen: string;
  referencia: string;
  procedencia: string;
  tipoDocumento: string;
  dependencia: string;
  fechaDocumento: string;
  tipoPeriodo: string;
  anioPeriodo: number | string | null;
  numeroPeriodo: number | string | null;
  modulosIds: string[];
  archivos: ArchivoAdjuntoRequest[];
}

const texto = (v: string | null | undefined): string | null => {
  const t = (v ?? '').trim();
  return t === '' ? null : t;
};

export function aEnteroONulo(v: number | string | null | undefined): number | null {
  if (v === null || v === undefined || String(v).trim() === '') return null;
  const n = Number(v);
  return Number.isFinite(n) ? n : Number.NaN;
}

/**
 * Arma el cuerpo de POST/PUT. Vacío = NULL; no se infiere el año desde la fecha del documento.
 * `versionEsperada` es el tokenConcurrencia recibido (null al crear).
 */
export function construirRequest(v: ValoresFormularioPublicacion, tokenConcurrencia: number | null): GuardarPublicacion {
  return {
    titulo: v.titulo.trim(),
    resumen: texto(v.resumen),
    referencia: texto(v.referencia),
    procedencia: texto(v.procedencia),
    tipoDocumento: texto(v.tipoDocumento),
    dependencia: texto(v.dependencia),
    fechaDocumento: texto(v.fechaDocumento),
    tipoPeriodo: texto(v.tipoPeriodo),
    anioPeriodo: aEnteroONulo(v.anioPeriodo),
    numeroPeriodo: aEnteroONulo(v.numeroPeriodo),
    modulosIds: [...v.modulosIds],
    archivos: v.archivos.map((a, i) => ({ archivoId: a.archivoId, orden: i + 1, etiqueta: texto(a.etiqueta) })),
    versionEsperada: tokenConcurrencia,
  };
}
