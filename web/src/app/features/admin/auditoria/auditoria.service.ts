import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from '../../../core/http/api-config';
import { PagedResult } from '../../../shared/models/paged-result';
import { EventoAuditoria } from './evento-auditoria';

@Injectable({ providedIn: 'root' })
export class AuditoriaService {
  private readonly http = inject(HttpClient);

  listar(pagina: number, tamano: number): Observable<PagedResult<EventoAuditoria>> {
    const params = new HttpParams().set('pagina', pagina).set('tamano', tamano);
    return this.http.get<PagedResult<EventoAuditoria>>(`${API_BASE}/auditoria`, { params });
  }
}
