import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from '../../../core/http/api-config';
import { PagedResult } from '../../../shared/models/paged-result';
import { NuevoUsuario } from './nuevo-usuario';
import { UsuarioListado } from './usuario-listado';

@Injectable({ providedIn: 'root' })
export class UsuariosService {
  private readonly http = inject(HttpClient);

  listar(pagina: number, tamano: number): Observable<PagedResult<UsuarioListado>> {
    const params = new HttpParams().set('pagina', pagina).set('tamano', tamano);
    return this.http.get<PagedResult<UsuarioListado>>(`${API_BASE}/admin/usuarios`, { params });
  }

  crear(body: NuevoUsuario): Observable<unknown> {
    return this.http.post<unknown>(`${API_BASE}/admin/usuarios`, body);
  }
}
