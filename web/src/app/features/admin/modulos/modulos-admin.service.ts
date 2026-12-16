import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from '../../../core/http/api-config';
import { GuardarModulo } from '../../../shared/models/guardar-modulo';
import { Modulo } from '../../../shared/models/modulo';

const BASE = `${API_BASE}/admin/modulos`;

@Injectable({ providedIn: 'root' })
export class ModulosAdminService {
  private readonly http = inject(HttpClient);

  listar(incluirInactivos = false): Observable<Modulo[]> {
    const params = new HttpParams().set('incluirInactivos', incluirInactivos);
    return this.http.get<Modulo[]>(BASE, { params });
  }

  crear(body: GuardarModulo): Observable<Modulo> {
    return this.http.post<Modulo>(BASE, body);
  }

  /** `versionEsperada` = tokenConcurrencia del módulo. */
  actualizar(id: string, body: GuardarModulo): Observable<Modulo> {
    return this.http.put<Modulo>(`${BASE}/${id}`, body);
  }

  archivar(id: string, tokenConcurrencia: number): Observable<Modulo> {
    return this.http.post<Modulo>(`${BASE}/${id}/archivar`, { versionEsperada: tokenConcurrencia });
  }
}
