import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PublicoService } from '../../features/publico/publico.service';
import { ArchivoPublico } from '../models/archivo-publico';
import { PublicacionPublicaResumen } from '../models/publicacion-publica-resumen';
import { ContextoVisor } from '../visor/contexto-visor';
import { VisorDocumentoModal } from '../visor/visor-documento-modal';
import { archivosDistintos } from '../util/archivos-distintos';
import { agruparPorAnio, periodoDentroDelAnio } from '../util/agrupar-publicaciones';
import { fechaDocumentoTexto } from '../util/fecha-documento';
import { esImagen } from '../util/es-imagen';
import { esVideo } from '../util/es-video';
import { etiquetaTipoDocumento } from '../util/tipo-documento';
import { BotonIcono } from './boton-icono';

/** Tipos que el visor puede mostrar en línea; el resto (por ejemplo pptx) solo se descarga. */
const VISIBLES = ['pdf', 'csv', 'png', 'jpeg', 'svg'];

/**
 * Documentos agrupados por año (en el orden que entrega la API) con el mes en palabras. Tabla en escritorio y tarjetas en móvil.
 * "Ver" abre el visor actual en un modal; "Descargar" baja el archivo. Con varios archivos, un botón los despliega en la fila.
 */
@Component({
  selector: 'app-lista-documentos',
  imports: [RouterLink, BotonIcono, VisorDocumentoModal],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; }
    .grupo { margin: 0 0 1.75rem; }
    h2.anio { margin: 0 0 .5rem; padding-bottom: .35rem; border-bottom: 2px solid var(--color-primario); font-size: 1.35rem; }
    table { width: 100%; border-collapse: collapse; }
    th { text-align: left; font-size: var(--texto-chico); color: var(--color-texto-suave); font-weight: 600; padding: .4rem .75rem; }
    td { padding: .7rem .75rem; vertical-align: top; border-top: 1px solid var(--color-borde-suave); min-width: 0; overflow-wrap: anywhere; }
    td.periodo { white-space: nowrap; font-weight: 600; width: 9rem; }
    td.tipo { width: 11rem; }
    td.col-archivos { width: 11rem; }
    .titulo { display: block; font-weight: 600; font-size: 1.05rem; line-height: 1.35; color: var(--color-profundo); }
    .meta { display: block; margin-top: .2rem; color: var(--color-texto-suave); font-size: var(--texto-chico); }
    .acciones-fila { display: flex; align-items: center; flex-wrap: wrap; gap: .25rem; }
    .desplegar { min-height: 2.25rem; padding: .25rem .7rem; font-size: var(--texto-chico); }
    .subarchivos { list-style: none; margin: .6rem 0 0; padding: 0; display: grid; gap: .25rem; }
    .subarchivos li { display: flex; align-items: center; gap: .25rem; min-width: 0; background: var(--color-superficie); border-radius: var(--radio); padding: .1rem .5rem; }
    .subarchivos .nombre { flex: 1; min-width: 0; overflow-wrap: anywhere; font-size: var(--texto-chico); }
    .ver-ficha { font-size: var(--texto-chico); font-weight: 600; }
    .sin-archivos { color: var(--color-texto-suave); font-size: var(--texto-chico); }
    .etiqueta-movil { display: none; }
    @media (max-width: 47.99rem) {
      thead { position: absolute; width: 1px; height: 1px; overflow: hidden; clip-path: inset(50%); }
      table, tbody { display: block; }
      tr { display: grid; grid-template-columns: minmax(0, 1fr); gap: .35rem; padding: .85rem 1rem; margin-bottom: .75rem; border: 1px solid var(--color-borde-suave); border-radius: var(--radio); }
      td { display: block; padding: 0; border: 0; width: auto !important; }
      td.periodo { white-space: normal; order: 2; }
      td.tipo { order: 3; }
      td.doc { order: 1; }
      td.col-archivos { order: 4; }
      .etiqueta-movil { display: inline; color: var(--color-texto-suave); font-weight: 400; font-size: var(--texto-chico); }
    }
  `,
  template: `
    @for (g of grupos(); track $index) {
      <section class="grupo" [attr.aria-labelledby]="'anio-' + $index">
        <h2 class="anio" [id]="'anio-' + $index">{{ g.anio ?? 'Sin período informado' }}</h2>
        <table>
          <caption class="solo-lectores">Documentos de {{ g.anio ?? 'período no informado' }}</caption>
          <thead>
            <tr><th scope="col">Documento</th><th scope="col">Período</th><th scope="col">Tipo</th><th scope="col">Archivos</th></tr>
          </thead>
          <tbody>
            @for (p of g.items; track p.id) {
              <tr>
                <td class="doc">
                  <a class="titulo" [routerLink]="['/publicaciones', p.slugId]" [queryParams]="desde() ? { desde: desde() } : null">{{ p.titulo }}</a>
                  @if (p.dependencia) { <span class="meta">{{ p.dependencia }}</span> }
                  @if (p.fechaDocumento) { <span class="meta">Fecha del documento: {{ fecha(p) }}</span> }
                  @if (abiertos().has(p.id) && otros(p).length > 1) {
                    <ul class="subarchivos" [id]="'archivos-' + p.id">
                      @for (a of otros(p); track a.archivoId) {
                        <li>
                          <span class="nombre">{{ nombre(a) }}</span>
                          @if (visible(a)) { <app-boton-icono icono="ver" [etiqueta]="'Ver ' + nombre(a)" titulo="Ver" (pulsado)="ver(p, a, $event)" /> }
                          <app-boton-icono icono="descargar" [etiqueta]="'Descargar ' + nombre(a)" titulo="Descargar" [href]="urlDescarga(p, a)" [descarga]="true" />
                        </li>
                      }
                    </ul>
                  }
                </td>
                <td class="periodo"><span class="etiqueta-movil">Período: </span>{{ periodo(p) }}</td>
                <td class="tipo"><span class="etiqueta-movil">Tipo: </span>{{ tipo(p) }}</td>
                <td class="col-archivos">
                  @if (otros(p).length === 0 && distintos(p).length > 0) {
                    <a class="ver-ficha" [routerLink]="['/publicaciones', p.slugId]" [queryParams]="desde() ? { desde: desde() } : null" [attr.aria-label]="enlaceMedia(p) + ' de ' + p.titulo">{{ enlaceMedia(p) }}</a>
                  } @else if (otros(p).length === 0) {
                    <span class="sin-archivos">Sin archivos</span>
                  } @else if (otros(p).length === 1) {
                    <div class="acciones-fila">
                      @if (visible(otros(p)[0])) { <app-boton-icono icono="ver" [etiqueta]="'Ver ' + nombre(otros(p)[0])" titulo="Ver" (pulsado)="ver(p, otros(p)[0], $event)" /> }
                      <app-boton-icono icono="descargar" [etiqueta]="'Descargar ' + nombre(otros(p)[0])" titulo="Descargar" [href]="urlDescarga(p, otros(p)[0])" [descarga]="true" />
                    </div>
                  } @else {
                    <button type="button" class="btn btn-secundario desplegar" [attr.aria-expanded]="abiertos().has(p.id)" [attr.aria-controls]="'archivos-' + p.id" (click)="alternar(p.id)">
                      {{ abiertos().has(p.id) ? 'Ocultar archivos' : otros(p).length + ' archivos' }}
                    </button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
      </section>
    }
    @if (visor(); as v) {
      <app-visor-documento [contexto]="v.contexto" [origen]="v.origen" (cerrado)="visor.set(null)" />
    }
  `,
})
export class ListaDocumentos {
  /** Archivos sin repetir (mismo sha256): se muestran y cuentan una sola vez. */
  protected distintos(p: PublicacionPublicaResumen): ArchivoPublico[] {
    return archivosDistintos(p.archivos);
  }

  /** Archivos que no son imagen ni video: fotos y videos se ven en la ficha, sin nombre ni botones en la lista. */
  protected otros(p: PublicacionPublicaResumen): ArchivoPublico[] {
    return this.distintos(p).filter((a) => !esImagen(a) && !esVideo(a));
  }

  /** Texto del enlace a la ficha cuando la publicación solo tiene fotos y/o video (se ven allí, no en la lista). */
  protected enlaceMedia(p: PublicacionPublicaResumen): string {
    const d = this.distintos(p);
    const v = d.some(esVideo);
    const i = d.some(esImagen);
    return v && i ? 'Ver fotos y video' : v ? 'Ver video' : 'Ver imágenes';
  }

  private readonly servicio = inject(PublicoService);

  readonly items = input.required<PublicacionPublicaResumen[]>();
  /** Ruta de la lista con sus filtros; la ficha la usa para volver sin perderlos. */
  readonly desde = input<string | null>(null);

  protected readonly grupos = computed(() => agruparPorAnio(this.items()));
  protected readonly abiertos = signal<ReadonlySet<string>>(new Set());
  protected readonly visor = signal<{ contexto: ContextoVisor; origen: HTMLElement | null } | null>(null);

  protected periodo(p: PublicacionPublicaResumen): string {
    return periodoDentroDelAnio(p);
  }

  protected tipo(p: PublicacionPublicaResumen): string {
    return etiquetaTipoDocumento(p.tipoDocumento);
  }

  protected fecha(p: PublicacionPublicaResumen): string {
    return fechaDocumentoTexto(p.fechaDocumento, p.anioPeriodo);
  }

  protected nombre(a: ArchivoPublico): string {
    return a.etiqueta || a.nombre;
  }

  protected visible(a: ArchivoPublico): boolean {
    return VISIBLES.includes(a.tipoValidado);
  }

  protected urlDescarga(p: PublicacionPublicaResumen, a: ArchivoPublico): string {
    return this.servicio.urlDescarga(p.id, a.archivoId);
  }

  protected alternar(id: string): void {
    const siguiente = new Set(this.abiertos());
    if (!siguiente.delete(id)) siguiente.add(id);
    this.abiertos.set(siguiente);
  }

  protected ver(p: PublicacionPublicaResumen, a: ArchivoPublico, ev: Event): void {
    const contexto: ContextoVisor = {
      nombre: this.nombre(a),
      tipoValidado: a.tipoValidado,
      tamanoBytes: a.tamanoBytes,
      urlVer: this.servicio.urlVer(p.id, a.archivoId),
      urlDescarga: this.servicio.urlDescarga(p.id, a.archivoId),
      cargarPaginaCsv: (pagina, tamano) => this.servicio.paginaCsv(p.id, a.archivoId, pagina, tamano),
    };
    this.visor.set({ contexto, origen: ev.currentTarget as HTMLElement });
  }
}
