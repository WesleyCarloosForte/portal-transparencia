import { PublicacionDetalle } from '../../../shared/models/publicacion-detalle';

/** Fábrica de datos inventados SOLO para pruebas. */
export function detallePrueba(cambios: Partial<PublicacionDetalle> = {}): PublicacionDetalle {
  return {
    id: 'p-1', slugId: 'nomina-de-prueba', titulo: 'Nómina de prueba', resumen: null, referencia: null, procedencia: null, tipoDocumento: null, dependencia: null,
    fechaDocumento: null, tipoPeriodo: null, anioPeriodo: null, numeroPeriodo: null, estado: 'draft', versionActual: 1, versionPublicada: null,
    publicadoEnUtc: null, activo: true, tokenConcurrencia: 5, creadoPor: 'u-1', editadoPor: null, creadoEnUtc: '2026-01-01T00:00:00Z',
    actualizadoEnUtc: '2026-01-01T00:00:00Z', modulos: [], archivos: [], revisiones: [], ...cambios,
  };
}
