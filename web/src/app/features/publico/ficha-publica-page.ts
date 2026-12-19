import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { mensajeDeError } from '../../core/http/mensaje-de-error';
import { PublicacionPublicaDetalle } from '../../shared/models/publicacion-publica-detalle';
import { FechaDocumentoPipe } from '../../shared/pipes/fecha-documento.pipe';
import { FechaPyLargaPipe } from '../../shared/pipes/fecha-py-larga.pipe';
import { BotonIcono } from '../../shared/ui/boton-icono';
import { GaleriaImagenes } from '../../shared/ui/galeria-imagenes';
import { esImagen } from '../../shared/util/es-imagen';
import { esVideo } from '../../shared/util/es-video';
import { ReproductorVideos } from '../../shared/ui/reproductor-videos';
import { archivosDistintos } from '../../shared/util/archivos-distintos';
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
  imports: [RouterLink, FechaPyLargaPipe, FechaDocumentoPipe, VisorDocumentoModal, BotonIcono, GaleriaImagenes, ReproductorVideos],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .migas ol { list-style: none; display: flex; flex-wrap: wrap; gap: .25rem .5rem; margin: 0 0 .5rem; padding: 0; font-size: var(--texto-chico); }
    .migas li + li::before { content: '/'; margin-right: .5rem; color: var(--color-texto-suave); }
    .migas li[aria-current] { color: var(--color-texto-suave); overflow-wrap: anywhere; }
    .volver { margin: 0 0 1rem; }
    .secciones { list-style: none; margin: 0; padding: 0; display: flex; flex-wrap: wrap; gap: .25rem .75rem; }
  `,
  template: `
    <main id="contenido" tabindex="-1" class="contenedor">
      <nav class="migas" aria-label="Ubicación">
        <ol>
          <li><a routerLink="/">Inicio</a></li>
          <li><a [routerLink]="base().ruta">{{ base().nombre }}</a></li>
          @if (seccionMiga(); as m) { <li><a [routerLink]="m.ruta">{{ m.nombre }}</a></li> }
          @if (ficha(); as f) { <li aria-current="page">{{ f.titulo }}</li> }
        </ol>
      </nav>
      <p class="volver"><a [routerLink]="volver().ruta" [queryParams]="volver().queryParams">Volver a {{ volver().nombre }}</a></p>
      @if (cargando()) {
        <p role="status">Cargando...</p>
      } @else if (noEncontrada()) {
        <h1>No encontramos esta publicación</h1>
        <p>Puede que el enlace sea incorrecto o que la publicación todavía no esté disponible.</p>
      } @else if (error()) {
        <p class="alerta alerta-error" role="alert">{{ error() }}</p>
        <button type="button" class="btn btn-secundario" (click)="cargar()">Reintentar</button>
      } @else if (ficha(); as f) {
        <h1>{{ f.titulo }}</h1>
        @if (f.estado === 'retirada') {
          <p class="alerta alerta-aviso" role="status">Esta publicación fue retirada y ya no está disponible para descarga.</p>
        } @else {
          @if (f.resumen) { <p>{{ f.resumen }}</p> }
          <dl class="datos">
            <div><dt>Período</dt><dd>{{ periodo(f) }}</dd></div>
            <div><dt>Fecha del documento</dt><dd>{{ f.fechaDocumento | fechaDocumento }}</dd></div>
            <div><dt>Publicada</dt><dd>{{ f.publicadoEnUtc | fechaPyLarga }}</dd></div>
            <div><dt>Versión</dt><dd>{{ f.version }}</dd></div>
            @if (f.dependencia) { <div><dt>Dependencia</dt><dd>{{ f.dependencia }}</dd></div> }
            @if (f.tipoDocumento) { <div><dt>Tipo de documento</dt><dd>{{ tipoEtiqueta(f.tipoDocumento) }}</dd></div> }
            @if (f.modulos.length > 0) {
              <div><dt>{{ f.modulos.length === 1 ? 'Sección' : 'Secciones' }}</dt><dd>
                <ul class="secciones">
                  @for (m of f.modulos; track m.id) { <li><a [routerLink]="ruta(m.slug)">{{ m.nombre }}</a></li> }
                </ul>
              </dd></div>
            }
            @if (f.referencia) { <div><dt>Referencia</dt><dd>{{ f.referencia }}</dd></div> }
          </dl>

          @if (archivos().length === 0) {
            <p>Esta publicación no tiene archivos.</p>
          }
          @if (otros().length > 0) {
            <section aria-labelledby="t-archivos">
              <h2 id="t-archivos">Archivos</h2>
              <ul class="lista-archivos">
                @for (a of otros(); track a.archivoId) {
                  <li>
                    <div class="fila-archivo">
                      <app-boton-icono icono="ver" [etiqueta]="'Ver ' + (a.etiqueta || a.nombre)" titulo="Ver" (pulsado)="ver(f, a, $event)" />
                      <app-boton-icono icono="descargar" [etiqueta]="'Descargar ' + (a.etiqueta || a.nombre)" titulo="Descargar" [href]="urlDescarga(f, a.archivoId)" [descarga]="true" />
                      <span class="nombre-archivo">{{ a.etiqueta || a.nombre }}</span>
                    </div>
                    <span class="ayuda">{{ a.nombre }} · {{ a.tipoValidado.toUpperCase() }} · {{ tamano(a.tamanoBytes) }}</span>
                  </li>
                }
              </ul>
            </section>
          }
          @if (videos().length > 0) {
            <app-reproductor-videos [publicacionId]="f.id" [titulo]="f.titulo" [videos]="videos()" />
          }
          @if (imagenes().length > 0) {
            <app-galeria-imagenes [publicacionId]="f.id" [titulo]="f.titulo" [imagenes]="imagenes()" />
          }

          @if (f.historial.length > 0) {
            <section aria-labelledby="t-historial">
              <h2 id="t-historial">Historial de versiones</h2>
              <ul>
                @for (h of f.historial; track h.version) {
                  <li>Versión {{ h.version }}, publicada el {{ h.publicadoEnUtc | fechaPyLarga }}{{ h.version === f.version ? ' (vigente)' : '' }}</li>
                }
              </ul>
            </section>
          }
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

  protected tamano(bytes: number): string {
    return tamanoLegible(bytes);
  }
}
