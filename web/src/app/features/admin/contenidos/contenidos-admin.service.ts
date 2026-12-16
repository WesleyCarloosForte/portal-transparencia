import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from '../../../core/http/api-config';
import { ContenidoAdmin } from '../../../shared/models/contenido-admin';
import { GuardarContenido } from '../../../shared/models/guardar-contenido';

const BASE = `${API_BASE}/admin/contenidos`;

@Injectable({ providedIn: 'root' })
export class ContenidosAdminService {
  private readonly http = inject(HttpClient);

  listar(grupo?: string): Observable<ContenidoAdmin[]> {
    const params = grupo ? new HttpParams().set('grupo', grupo) : new HttpParams();
    return this.http.get<ContenidoAdmin[]>(BASE, { params });
  }

  crear(body: GuardarContenido): Observable<ContenidoAdmin> {
    return this.http.post<ContenidoAdmin>(BASE, body);
  }

  actualizar(id: string, body: GuardarContenido): Observable<ContenidoAdmin> {
    return this.http.put<ContenidoAdmin>(`${BASE}/${id}`, body);
  }

  cambiarVisibilidad(id: string, visible: boolean, versionEsperada: number): Observable<ContenidoAdmin> {
    return this.http.post<ContenidoAdmin>(`${BASE}/${id}/visibilidad`, { visible, versionEsperada });
  }
}
