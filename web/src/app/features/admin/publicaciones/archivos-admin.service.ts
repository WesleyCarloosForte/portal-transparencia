import { HttpClient, HttpEventType } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, filter, map } from 'rxjs';
import { API_BASE } from '../../../core/http/api-config';
import { ArchivoSubido } from '../../../shared/models/archivo-subido';
import { VistaPreviaCsv } from '../../../shared/models/vista-previa-csv';
import { ProgresoSubida } from './progreso-subida';

/** Tope de la carga: el mismo valor que la API y nginx (docs/PLAN_FASE_3.md, 1.3). */
export const TOPE_BYTES = 25 * 1024 * 1024;

export interface OpcionesSubida {
  /** `windows-1252` solo con confirmación explícita. */
  codificacion?: string | null;
  confirmarCodificacion?: boolean;
}

@Injectable({ providedIn: 'root' })
export class ArchivosAdminService {
  private readonly http = inject(HttpClient);

  /** Sube el archivo (multipart, campo `archivo`) y emite el porcentaje y al final el ArchivoDto. */
  subir(archivo: File, opciones: OpcionesSubida = {}): Observable<ProgresoSubida> {
    const datos = new FormData();
    datos.append('archivo', archivo, archivo.name);
    if (opciones.codificacion) datos.append('codificacion', opciones.codificacion);
    if (opciones.confirmarCodificacion) datos.append('confirmarCodificacion', 'true');
    return this.http.post<ArchivoSubido>(`${API_BASE}/admin/archivos`, datos, { observe: 'events', reportProgress: true }).pipe(
      map((ev): ProgresoSubida | null => {
        if (ev.type === HttpEventType.UploadProgress) {
          return { porcentaje: ev.total ? Math.min(100, Math.round((100 * ev.loaded) / ev.total)) : null, archivo: null };
        }
        return ev.type === HttpEventType.Response ? { porcentaje: 100, archivo: ev.body } : null;
      }),
      filter((p): p is ProgresoSubida => p !== null),
    );
  }

  vistaPrevia(archivoId: string): Observable<VistaPreviaCsv> {
    return this.http.get<VistaPreviaCsv>(`${API_BASE}/admin/archivos/${archivoId}/vista-previa`);
  }

  urlDescarga(publicacionId: string, archivoId: string): string {
    return `${API_BASE}/admin/publicaciones/${publicacionId}/archivos/${archivoId}/descargar`;
  }
}
