import { OpcionFiltro } from './opcion-filtro';
import { SeccionFiltro } from './seccion-filtro';

/** Contrato GET /api/publico/publicaciones/filtros: solo opciones con documentos. */
export interface FiltrosPublicos {
  anios: OpcionFiltro<number>[];
  meses: OpcionFiltro<number>[];
  tipos: OpcionFiltro<string>[];
  secciones: SeccionFiltro[];
}
