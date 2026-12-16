import { Observable } from 'rxjs';
import { PaginaCsvPublica } from '../models/pagina-csv-publica';

/**
 * Datos que el modal entrega a cada lector. No depende de la pantalla de origen: público y administración
 * pueden armar el mismo contexto con sus propias URLs.
 */
export interface ContextoVisor {
  nombre: string;
  tipoValidado: string;
  tamanoBytes: number;
  /** URL para mostrar en línea (disposicion=inline). */
  urlVer: string;
  /** URL de descarga (attachment). */
  urlDescarga: string;
  /** Pide una página del CSV (solo se usa si tipoValidado es csv). */
  cargarPaginaCsv?: (pagina: number, tamano: number) => Observable<PaginaCsvPublica>;
}
