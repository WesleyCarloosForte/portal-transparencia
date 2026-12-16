import { PublicacionDetalle } from '../../../shared/models/publicacion-detalle';

export type PasoPublicarAhora = 'enviar-revision' | 'aprobar' | 'publicar';

/** Avance del flujo corto. `fallo` conserva el último estado conocido y el paso que no se pudo hacer. */
export interface ProgresoPublicarAhora {
  fase: 'en-curso' | 'listo' | 'fallo';
  /** Paso que se está ejecutando (en-curso) o que falló (fallo). */
  paso?: PasoPublicarAhora;
  /** Último estado confirmado por el servidor. */
  detalle: PublicacionDetalle;
  error?: unknown;
}
