import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from '../../core/http/api-config';
import { ContenidoPublico } from '../../shared/models/contenido-publico';

export type GrupoContenido = 'servicio' | 'autoridad' | 'ciudad' | 'contacto';

@Injectable({ providedIn: 'root' })
export class ContenidosPublicosService {
  private readonly http = inject(HttpClient);

  listar(grupo: GrupoContenido): Observable<ContenidoPublico[]> {
    return this.http.get<ContenidoPublico[]>(`${API_BASE}/publico/contenidos`, { params: new HttpParams().set('grupo', grupo) });
  }
}
