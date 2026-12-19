import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from '../../core/http/api-config';
import { RedesSociales } from '../../shared/models/redes-sociales';

const BASE = `${API_BASE}/publico/redes-sociales`;

@Injectable({ providedIn: 'root' })
export class RedesSocialesService {
  private readonly http = inject(HttpClient);

  obtener(): Observable<RedesSociales> {
    return this.http.get<RedesSociales>(BASE);
  }
}
