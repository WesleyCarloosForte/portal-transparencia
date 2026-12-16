import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, Subscriber } from 'rxjs';
import { API_BASE } from '../../../core/http/api-config';
import { FiltrosPublicacionesAdmin } from '../../../shared/models/filtros-publicaciones-admin';
import { GuardarPublicacion } from '../../../shared/models/guardar-publicacion';
import { PagedResult } from '../../../shared/models/paged-result';
import { PublicacionDetalle } from '../../../shared/models/publicacion-detalle';
import { PublicacionResumen } from '../../../shared/models/publicacion-resumen';
import { TransicionRequest } from '../../../shared/models/transicion-request';
import { PasoPublicarAhora, ProgresoPublicarAhora } from './progreso-publicar-ahora';

export type AccionTransicion = 'enviar-revision' | 'aprobar' | 'rechazar' | 'publicar' | 'archivar';

const BASE = `${API_BASE}/admin/publicaciones`;

/** Siguiente paso del flujo corto según el estado; null si no hay nada que hacer. */
export function pasosPendientes(estado: string): PasoPublicarAhora[] {
  switch (estado) {
    case 'draft':
      return ['enviar-revision', 'aprobar', 'publicar'];
    case 'in_review':
      return ['aprobar', 'publicar'];
    case 'approved':
      return ['publicar'];
    default:
      return [];
  }
}

@Injectable({ providedIn: 'root' })
export class PublicacionesAdminService {
  private readonly http = inject(HttpClient);

  listar(f: FiltrosPublicacionesAdmin): Observable<PagedResult<PublicacionResumen>> {
    let params = new HttpParams().set('pagina', f.pagina).set('tamano', f.tamano);
    if (f.estado) params = params.set('estado', f.estado);
    if (f.moduloId) params = params.set('moduloId', f.moduloId);
    if (f.anioPeriodo != null) params = params.set('anioPeriodo', f.anioPeriodo);
    if (f.q?.trim()) params = params.set('q', f.q.trim());
    return this.http.get<PagedResult<PublicacionResumen>>(BASE, { params });
  }

  obtener(id: string): Observable<PublicacionDetalle> {
    return this.http.get<PublicacionDetalle>(`${BASE}/${id}`);
  }

  crear(body: GuardarPublicacion): Observable<PublicacionDetalle> {
    return this.http.post<PublicacionDetalle>(BASE, body);
  }

  actualizar(id: string, body: GuardarPublicacion): Observable<PublicacionDetalle> {
    return this.http.put<PublicacionDetalle>(`${BASE}/${id}`, body);
  }

  nuevaVersion(id: string, tokenConcurrencia: number): Observable<PublicacionDetalle> {
    return this.http.post<PublicacionDetalle>(`${BASE}/${id}/nueva-version`, { versionEsperada: tokenConcurrencia });
  }

  /** `versionEsperada` es el tokenConcurrencia recibido; el motivo siempre es opcional. */
  transicionar(id: string, accion: AccionTransicion, tokenConcurrencia: number, motivo?: string): Observable<PublicacionDetalle> {
    const body: TransicionRequest = { versionEsperada: tokenConcurrencia };
    const m = motivo?.trim();
    if (m) body.motivo = m;
    return this.http.post<PublicacionDetalle>(`${BASE}/${id}/${accion}`, body);
  }

  /**
   * Flujo corto: enviar -> aprobar -> publicar, usando el token de cada respuesta.
   * Nunca emite error: si un paso falla emite `fallo` con el último estado confirmado.
   */
  publicarAhora(inicial: PublicacionDetalle): Observable<ProgresoPublicarAhora> {
    return new Observable((sub: Subscriber<ProgresoPublicarAhora>) => {
      const pasos = pasosPendientes(inicial.estado);
      let activo = true;
      const correr = (i: number, actual: PublicacionDetalle): void => {
        if (!activo) return;
        if (i >= pasos.length) {
          sub.next({ fase: 'listo', detalle: actual });
          sub.complete();
          return;
        }
        const paso = pasos[i];
        sub.next({ fase: 'en-curso', paso, detalle: actual });
        this.transicionar(actual.id, paso, actual.tokenConcurrencia).subscribe({
          next: (siguiente) => correr(i + 1, siguiente),
          error: (error) => {
            sub.next({ fase: 'fallo', paso, detalle: actual, error });
            sub.complete();
          },
        });
      };
      if (pasos.length === 0) {
        sub.next({ fase: 'fallo', detalle: inicial, error: new Error('estado-sin-pasos') });
        sub.complete();
      } else {
        correr(0, inicial);
      }
      return () => {
        activo = false;
      };
    });
  }
}
