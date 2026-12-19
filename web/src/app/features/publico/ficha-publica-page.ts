import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { mensajeDeError } from '../../core/http/mensaje-de-error';
import { PublicacionPublicaDetalle } from '../../shared/models/publicacion-publica-detalle';
import { FechaDocumentoPipe } from '../../shared/pipes/fecha-documento.pipe';
import { FechaPyLargaPipe } from '../../shared/pipes/fecha-py-larga.pipe';
import { IconoSitio } from '../../shared/ui/icono-sitio';
import { GaleriaImagenes } from '../../shared/ui/galeria-imagenes';
import { esImagen } from '../../shared/util/es-imagen';
import { esVideo } from '../../shared/util/es-video';
import { ReproductorVideos } from '../../shared/ui/reproductor-videos';
import { archivosDistintos } from '../../shared/util/archivos-distintos';
import { fechaDocumentoTexto } from '../../shared/util/fecha-documento';
import { descripcionPeriodo } from '../../shared/util/periodo';
import { rutaDesdeSegura } from '../../shared/util/ruta-desde';
import { rutaSeccion } from '../../shared/util/ruta-seccion';
import { SECCION_NOTICIAS } from '../home/portada-noticias';
import { etiquetaTipoDocumento } from '../../shared/util/tipo-documento';
import { tamanoLegible } from '../../shared/util/tamano';
import { ContextoVisor } from '../../shared/visor/contexto-visor';
import { VisorDocumentoModal } from '../../shared/visor/visor-documento-modal';
import { ArchivoPublico } from '../../shared/models/archivo-publico';
import { PublicoService } from './publico.service';

export { tamanoLegible };

@Component({
  selector: 'app-ficha-publica-page',
  imports: [RouterLink, FechaPyLargaPipe, FechaDocumentoPipe, VisorDocumentoModal, IconoSitio, GaleriaImagenes, ReproductorVideos],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .col { max-width: 52rem; }
    .meta { margin: calc(var(--sp-3) * -1) 0 var(--sp-5); color: var(--color-texto-suave); }
    .resumen { margin: 0 0 var(--sp-5); max-width: 46rem; }
    .archivos { margin-top: var(--sp-6); }
    li.fila { display: flex; flex-wrap: wrap; align-items: center; gap: var(--sp-1) var(--sp-4); min-height: 4.5rem; padding: var(--sp-3) 0; }
    .txt { flex: 1 1 14rem; min-width: 0; }
    .nombre { display: block; font-weight: 600; line-height: 1.35; overflow-wrap: anywhere; }
    .dato { margin: 2px 0 0; font-size: var(--fs-chico); color: var(--color-texto-suave); overflow-wrap: anywhere; }
    .acciones { flex: none; display: flex; align-items: center; gap: var(--sp-1); }
    .accion { display: inline-flex; align-items: center; min-height: var(--alto-toque); padding: 0 var(--sp-3); font: inherit; font-weight: 600; color: var(--color-primario); background: none; border: 0; text-decoration: underline; text-underline-offset: 3px; cursor: pointer; }
    .accion:hover { color: var(--color-primario-hover); }
    .accion.principal { padding: 0 var(--sp-5); color: #fff; background: var(--color-primario); border-radius: var(--radio); text-decoration: none; }
    .accion.principal:hover { background: var(--color-primario-hover); color: #fff; }
    details { margin-top: var(--sp-6); border-top: 1px solid var(--color-borde-suave); }
    summary { display: flex; align-items: center; justify-content: space-between; min-height: 3.5rem; font-weight: 600; color: var(--color-profundo); cursor: pointer; list-style: none; }
    summary::-webkit-details-marker { display: none; }
    summary app-icono-sitio { transition: none; }
    details[open] summary app-icono-sitio { transform: rotate(180deg); }
    dl { margin: 0 0 var(--sp-4); display: grid; grid-template-columns: minmax(0, max-content) minmax(0, 1fr); gap: var(--sp-2) var(--sp-5); }
    dt { color: var(--color-texto-suave); }
    dd { margin: 0; overflow-wrap: anywhere; }
    .secciones, .historial { list-style: none; margin: 0; padding: 0; }
    .historial { margin-top: var(--sp-4); }
    h3 { margin: var(--sp-4) 0 var(--sp-1); font-size: 1rem; font-weight: 600; color: var(--color-profundo); }
    @media (max-width: 30rem) { dl { grid-template-columns: minmax(0, 1fr); gap: 0; } dd { margin-bottom: var(--sp-3); } }
    @media (min-width: 45rem) { .accion.principal { padding: 0 var(--sp-4); } }
  `,
  template: `
    <main id="contenido" tabindex="-1" class="contenedor">
      <a class="volver" [routerLink]="volver().ruta" [queryParams]="volver().queryParams"><app-icono-sitio nombre="atras" />Volver a {{ volver().nombre }}</a>
      @if (cargando()) {
        <p role="status" class="vacio">Cargando...</p>
      } @else if (noEncontrada()) {
        <h1>No encontramos esta publicación</h1>
        <p>Puede que el enlace sea incorrecto o que la publicación todavía no esté disponible.</p>
      } @else if (error()) {
        <p class="alerta alerta-error" role="alert">{{ error() }}</p>
        <button type="button" class="btn btn-secundario" (click)="cargar()">Reintentar</button>
      } @else if (ficha(); as f) {
        <div class="col"><h1>{{ f.titulo }}</h1></div>
        @if (f.estado === 'retirada') {
          <p class="alerta alerta-aviso col" role="status">Esta publicación fue retirada y ya no está disponible para descarga.</p>
        } @else {
          <div class="col">
            @if (meta(f)) { <p class="meta">{{ meta(f) }}</p> }
            @if (f.resumen) { <p class="resumen">{{ f.resumen }}</p> }
          </div>
          @if (videos().length > 0) {
            <app-reproductor-videos [publicacionId]="f.id" [titulo]="f.titulo" [videos]="videos()" />
          }
          @if (imagenes().length > 0) {
            <app-galeria-imagenes [publicacionId]="f.id" [titulo]="f.titulo" [imagenes]="imagenes()" />
          }
          <div class="col">
            @if (archivos().length === 0) {
              <p class="suave">Esta publicación no tiene archivos.</p>
            }
            @if (otros().length > 0) {
              <section class="archivos" aria-labelledby="t-archivos">
                <h2 id="t-archivos">{{ otros().length === 1 ? 'Documento' : 'Documentos' }}</h2>
                <ul class="filas lista-archivos">
                  @for (a of otros(); track a.archivoId) {
                    <li class="fila">
                      <div class="txt">
                        <span class="nombre">{{ a.etiqueta || a.nombre }}</span>
                        <p class="dato">{{ detalle(a) }}</p>
                      </div>
                      <div class="acciones">
                        <button type="button" class="accion principal" [attr.aria-label]="'Ver ' + (a.etiqueta || a.nombre)" (click)="ver(f, a, $event)">Ver</button>
                        <a class="accion" [href]="urlDescarga(f, a.archivoId)" download [attr.aria-label]="'Descargar ' + (a.etiqueta || a.nombre)">Descargar</a>
                      </div>
                    </li>
                  }
                </ul>
              </section>
            }

            <details>
              <summary>Datos del documento <app-icono-sitio nombre="abajo" /></summary>
              <dl>
                <dt>Período</dt><dd>{{ periodo(f) }}</dd>
                <dt>Fecha del documento</dt><dd>{{ f.fechaDocumento | fechaDocumento }}</dd>
                <dt>Publicada</dt><dd>{{ f.publicadoEnUtc | fechaPyLarga }}</dd>
                <dt>Versión</dt><dd>{{ f.version }}</dd>
                @if (f.dependencia) { <dt>Dependencia</dt><dd>{{ f.dependencia }}</dd> }
                @if (f.tipoDocumento) { <dt>Tipo de documento</dt><dd>{{ tipoEtiqueta(f.tipoDocumento) }}</dd> }
                @if (f.modulos.length > 0) {
                  <dt>{{ f.modulos.length === 1 ? 'Sección' : 'Secciones' }}</dt>
                  <dd>
                    <ul class="secciones">
                      @for (m of f.modulos; track m.id) { <li><a [routerLink]="ruta(m.slug)">{{ m.nombre }}</a></li> }
                    </ul>
                  </dd>
                }
                @if (f.referencia) { <dt>Referencia</dt><dd>{{ f.referencia }}</dd> }
              </dl>
              @if (f.historial.length > 0) {
                <h3 id="t-historial">Historial de versiones</h3>
                <ul class="historial" aria-labelledby="t-historial">
                  @for (h of f.historial; track h.version) {
                    <li>Versión {{ h.version }}, publicada el {{ h.publicadoEnUtc | fechaPyLarga }}{{ h.version === f.version ? ' (vigente)' : '' }}</li>
                  }
                </ul>
              }
            </details>
          </div>
        }
      }
    </main>
    @if (visor(); as v) {
      <app-visor-documento [contexto]="v.contexto" [origen]="v.origen" (cerrado)="visor.set(null)" />
    }
  `,
})
export class FichaPublicaPage {
  private readonly servicio = inject(PublicoService);

  readonly slugId = input.required<string>();
  /** Lista de origen con sus filtros (ruta interna). Cualquier otro valor se ignora. */
  readonly desde = input<string | undefined>();

  protected readonly ficha = signal<PublicacionPublicaDetalle | null>(null);
  protected readonly cargando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly noEncontrada = signal(false);
  protected readonly visor = signal<{ contexto: ContextoVisor; origen: HTMLElement | null } | null>(null);

  private readonly origen = computed(() => rutaDesdeSegura(this.desde()));
  private readonly esNoticia = computed(() => {
    const m = this.ficha()?.modulos ?? [];
    return m.length > 0 && m.every((x) => x.slug === SECCION_NOTICIAS);
  });
  /** Primera sección que no es noticias; la ficha usa esa para ubicarse cuando no viene "desde". */
  private readonly seccionPrincipal = computed(() => {
    const m = this.ficha()?.modulos ?? [];
    return m.find((x) => x.slug !== SECCION_NOTICIAS) ?? m[0] ?? null;
  });
  private readonly rutaOrigen = computed(() => {
    const o = this.origen();
    if (this.esNoticia()) return o?.ruta === '/noticias' ? o : { ruta: '/noticias', queryParams: {} };
    if (o) return o;
    const s = this.seccionPrincipal();
    return { ruta: s ? rutaSeccion(s.slug) : '/transparencia', queryParams: {} };
  });

  /** Archivos sin repetir (mismo sha256), mostrados una sola vez. */
  protected readonly archivos = computed(() => archivosDistintos(this.ficha()?.archivos ?? []));
  protected readonly imagenes = computed(() => this.archivos().filter(esImagen));
  protected readonly videos = computed(() => this.archivos().filter(esVideo));
  protected readonly otros = computed(() => this.archivos().filter((a) => !esImagen(a) && !esVideo(a)));
  protected readonly base = computed(() => (this.esNoticia() ? { ruta: '/noticias', nombre: 'Noticias' } : { ruta: '/transparencia', nombre: 'Transparencia' }));
  /** Tercer nivel de las migas: la sección real, salvo que sea la raíz ya mostrada. */
  protected readonly seccionMiga = computed(() => {
    if (this.esNoticia()) return null;
    const r = this.rutaOrigen().ruta;
    if (r === '/transparencia') return null;
    const nombre = this.nombreRuta(r);
    return nombre ? { ruta: r, nombre } : null;
  });
  protected readonly volver = computed(() => {
    const o = this.rutaOrigen();
    const nombre = o.ruta === '/transparencia' ? 'Transparencia' : o.ruta === '/noticias' ? 'Noticias' : (this.nombreRuta(o.ruta) ?? 'la lista');
    return { ruta: o.ruta, queryParams: o.queryParams, nombre };
  });

  constructor() {
    effect(() => {
      this.slugId();
      this.cargar();
    });
  }

  private peticion = 0;

  protected cargar(): void {
    const turno = ++this.peticion;
    this.cargando.set(true);
    this.error.set(null);
    this.noEncontrada.set(false);
    this.servicio.publicacion(this.slugId()).subscribe({
      next: (f) => { if (turno !== this.peticion) return; this.ficha.set(f); this.cargando.set(false); },
      error: (e) => {
        if (turno !== this.peticion) return;
        this.ficha.set(null);
        this.cargando.set(false);
        if (e instanceof HttpErrorResponse && e.status === 404) this.noEncontrada.set(true);
        else this.error.set(mensajeDeError(e, 'No se pudo cargar la publicación. Intente nuevamente.'));
      },
    });
  }

  private nombreRuta(ruta: string): string | null {
    if (ruta === '/nominas') return 'Nóminas';
    const m = this.ficha()?.modulos.find((x) => rutaSeccion(x.slug) === ruta);
    return m?.nombre ?? null;
  }

  protected ruta(slug: string): string {
    return rutaSeccion(slug);
  }

  protected tipoEtiqueta(t: string | null | undefined): string {
    return etiquetaTipoDocumento(t);
  }

  protected periodo(f: PublicacionPublicaDetalle): string {
    return descripcionPeriodo(f.tipoPeriodo, f.anioPeriodo, f.numeroPeriodo);
  }

  protected urlDescarga(f: PublicacionPublicaDetalle, archivoId: string): string {
    return this.servicio.urlDescarga(f.id, archivoId);
  }

  protected ver(f: PublicacionPublicaDetalle, a: ArchivoPublico, ev: Event): void {
    const contexto: ContextoVisor = {
      nombre: a.etiqueta || a.nombre,
      tipoValidado: a.tipoValidado,
      tamanoBytes: a.tamanoBytes,
      urlVer: this.servicio.urlVer(f.id, a.archivoId),
      urlDescarga: this.servicio.urlDescarga(f.id, a.archivoId),
      cargarPaginaCsv: (pagina, tamano) => this.servicio.paginaCsv(f.id, a.archivoId, pagina, tamano),
    };
    this.visor.set({ contexto, origen: ev.currentTarget as HTMLElement });
  }

  protected detalle(a: ArchivoPublico): string {
    const base = `${a.tipoValidado.toUpperCase()} · ${tamanoLegible(a.tamanoBytes)}`;
    return a.etiqueta && a.etiqueta !== a.nombre ? `${a.nombre} · ${base}` : base;
  }

  /** Línea bajo el título: período y secciones, solo lo que existe. */
  protected meta(f: PublicacionPublicaDetalle): string {
    const p = this.esNoticia()
      ? (f.fechaDocumento ? fechaDocumentoTexto(f.fechaDocumento, f.anioPeriodo) : '')
      : f.anioPeriodo !== null || f.numeroPeriodo !== null ? this.periodo(f) : '';
    const sec = f.modulos.filter((m) => m.slug !== SECCION_NOTICIAS).map((m) => m.nombre).join(', ');
    return [p ? p.charAt(0).toUpperCase() + p.slice(1) : '', sec].filter((x) => !!x).join(', ');
  }

  protected tamano(bytes: number): string {
    return tamanoLegible(bytes);
  }
}
