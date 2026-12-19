import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from '../../../core/http/api-config';
import { ActualizarRedesSociales } from '../../../shared/models/actualizar-redes-sociales';
import { RedesSociales } from '../../../shared/models/redes-sociales';

const BASE = `${API_BASE}/admin/redes-sociales`;

@Injectable({ providedIn: 'root' })
export class RedesSocialesAdminService {
  private readonly http = inject(HttpClient);

  obtener(): Observable<RedesSociales> {
    return this.http.get<RedesSociales>(BASE);
  }

  guardar(body: ActualizarRedesSociales): Observable<RedesSociales> {
    return this.http.put<RedesSociales>(BASE, body);
  }
}
