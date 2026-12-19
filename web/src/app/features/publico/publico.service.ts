import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE } from '../../core/http/api-config';
import { ConsultaFiltrosPublicos } from '../../shared/models/consulta-filtros-publicos';
import { FiltrosPublicacionesPublicas } from '../../shared/models/filtros-publicaciones-publicas';
import { FiltrosPublicos } from '../../shared/models/filtros-publicos';
import { ModuloPublico } from '../../shared/models/modulo-publico';
import { PaginaCsvPublica } from '../../shared/models/pagina-csv-publica';
import { PagedResult } from '../../shared/models/paged-result';
import { PublicacionPublicaDetalle } from '../../shared/models/publicacion-publica-detalle';
import { PublicacionPublicaResumen } from '../../shared/models/publicacion-publica-resumen';

const BASE = `${API_BASE}/publico`;

@Injectable({ providedIn: 'root' })
export class PublicoService {
  private readonly http = inject(HttpClient);

  modulos(): Observable<ModuloPublico[]> {
    return this.http.get<ModuloPublico[]>(`${BASE}/modulos`);
  }

  modulo(slug: string): Observable<ModuloPublico> {
    return this.http.get<ModuloPublico>(`${BASE}/modulos/${encodeURIComponent(slug)}`);
  }

  publicaciones(f: FiltrosPublicacionesPublicas): Observable<PagedResult<PublicacionPublicaResumen>> {
    let params = new HttpParams().set('pagina', f.pagina).set('tamano', f.tamano);
    if (f.moduloSlug) params = params.set('moduloSlug', f.moduloSlug);
    if (f.excluirModuloSlug) params = params.set('excluirModuloSlug', f.excluirModuloSlug);
    if (f.anioPeriodo != null) params = params.set('anioPeriodo', f.anioPeriodo);
    if (f.numeroPeriodo != null) params = params.set('numeroPeriodo', f.numeroPeriodo);
    if (f.q?.trim()) params = params.set('q', f.q.trim());
    if (f.mes != null) params = params.set('mes', f.mes);
    if (f.tipoDocumento) params = params.set('tipoDocumento', f.tipoDocumento);
    if (f.letra) params = params.set('letra', f.letra);
    if (f.orden) params = params.set('orden', f.orden);
    return this.http.get<PagedResult<PublicacionPublicaResumen>>(`${BASE}/publicaciones`, { params });
  }

  /** Opciones de filtro con documentos; cada lista ignora su propio filtro. */
  filtros(c: ConsultaFiltrosPublicos): Observable<FiltrosPublicos> {
    let params = new HttpParams();
    if (c.q?.trim()) params = params.set('q', c.q.trim());
    if (c.moduloSlug) params = params.set('moduloSlug', c.moduloSlug);
    if (c.excluirModuloSlug) params = params.set('excluirModuloSlug', c.excluirModuloSlug);
    if (c.anioPeriodo != null) params = params.set('anioPeriodo', c.anioPeriodo);
    if (c.mes != null) params = params.set('mes', c.mes);
    if (c.tipoDocumento) params = params.set('tipoDocumento', c.tipoDocumento);
    if (c.dependencia) params = params.set('dependencia', c.dependencia);
    return this.http.get<FiltrosPublicos>(`${BASE}/publicaciones/filtros`, { params });
  }

  publicacion(slugId: string): Observable<PublicacionPublicaDetalle> {
    return this.http.get<PublicacionPublicaDetalle>(`${BASE}/publicaciones/${encodeURIComponent(slugId)}`);
  }

  urlDescarga(publicacionId: string, archivoId: string): string {
    return `${BASE}/publicaciones/${publicacionId}/archivos/${archivoId}/descargar`;
  }

  /** URL para mostrar en línea (solo pdf, png, jpeg, svg, mp4 y csv; la API rechaza el resto). */
  urlVer(publicacionId: string, archivoId: string): string {
    return `${this.urlDescarga(publicacionId, archivoId)}?disposicion=inline`;
  }

  /** Una página del CSV publicado (tamano de 1 a 200). Al desuscribirse se cancela la petición. */
  paginaCsv(publicacionId: string, archivoId: string, pagina: number, tamano: number): Observable<PaginaCsvPublica> {
    const params = new HttpParams().set('pagina', pagina).set('tamano', tamano);
    return this.http.get<PaginaCsvPublica>(`${BASE}/publicaciones/${publicacionId}/archivos/${archivoId}/csv`, { params });
  }
}
