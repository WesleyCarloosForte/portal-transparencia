import { ArchivoSubido } from '../../../shared/models/archivo-subido';

export interface ProgresoSubida {
  porcentaje: number | null;
  /** Solo viene cuando la carga terminó. */
  archivo: ArchivoSubido | null;
}
