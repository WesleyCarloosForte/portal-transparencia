import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SECCION_NOTICIAS } from '../../features/home/portada-noticias';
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
import { nombreFila } from '../util/nombre-fila';

/** Tipos que el visor puede mostrar en línea; el resto (por ejemplo pptx) solo se descarga. */
const VISIBLES = ['pdf', 'csv', 'png', 'jpeg', 'svg'];

interface FilaVista {
  p: PublicacionPublicaResumen;
  nombre: string;
  datos: string;
}

interface GrupoVista {
  anio: number | null;
  filas: FilaVista[];
}

const capitalizar = (t: string): string => t.charAt(0).toUpperCase() + t.slice(1);

/**
 * Documentos agrupados por año (en el orden que entrega la API), una fila por documento con línea fina.
 * Un archivo que se puede abrir: "Ver" (visor actual, acción principal) y "Descargar" (secundaria). Un archivo que no
 * (por ejemplo pptx): solo "Descargar". Varios archivos: "Abrir" lleva a la ficha. Solo fotos o video: enlace a la ficha.
 * Con `seccion`, un prefijo repetido del título se acorta; el nombre completo queda como nombre accesible del enlace.
 */
@Component({
  selector: 'app-lista-documentos',
  imports: [RouterLink, VisorDocumentoModal],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; }
    .grupo { margin: 0; }
    h2.anio { display: block; margin: var(--sp-7) 0 var(--sp-2); font-size: var(--fs-anio); line-height: 1; font-weight: 600; font-variant-numeric: tabular-nums; color: var(--color-profundo); }
    .grupo:first-child h2.anio { margin-top: var(--sp-5); }
    li.fila { display: flex; flex-wrap: wrap; align-items: center; gap: var(--sp-1) var(--sp-4); min-height: 4.5rem; padding: var(--sp-3) 0; }
    .txt { flex: 1 1 16rem; min-width: 0; }
    .titulo { display: block; font-weight: 600; line-height: 1.35; color: var(--color-texto); text-decoration: none; overflow-wrap: anywhere; }
    .titulo:hover { text-decoration: underline; }
    .datos { margin: 2px 0 0; font-size: var(--fs-chico); color: var(--color-texto-suave); overflow-wrap: anywhere; }
    .acciones { flex: none; display: flex; align-items: center; gap: var(--sp-1); }
    .accion { display: inline-flex; align-items: center; min-height: var(--alto-toque); padding: 0 var(--sp-3); font: inherit; font-weight: 600; color: var(--color-primario); background: none; border: 0; text-decoration: underline; text-underline-offset: 3px; cursor: pointer; }
    .accion:hover { color: var(--color-primario-hover); }
    .accion.principal { padding: 0 var(--sp-5); color: #fff; background: var(--color-primario); border-radius: var(--radio); text-decoration: none; }
    .accion.principal:hover { background: var(--color-primario-hover); color: #fff; }
    .sin-archivos { font-size: var(--fs-chico); color: var(--color-texto-suave); }
    @media (max-width: 44.99rem) { .txt { flex-basis: 100%; } }
    @media (min-width: 45rem) { .accion.principal { padding: 0 var(--sp-4); } }
  `,
  template: `
    @for (g of grupos(); track $index) {
      <section class="grupo" [attr.aria-labelledby]="'anio-' + $index">
        <h2 class="anio" [id]="'anio-' + $index">{{ g.anio ?? 'Sin período informado' }}</h2>
        <ul class="filas">
          @for (f of g.filas; track f.p.id) {
            <li class="fila">
              <div class="txt">
                <a class="titulo" [routerLink]="['/publicaciones', f.p.slugId]" [queryParams]="desde() ? { desde: desde() } : null" [attr.aria-label]="f.nombre !== f.p.titulo ? f.p.titulo : null">{{ f.nombre }}</a>
                @if (f.datos) { <p class="datos">{{ f.datos }}</p> }
              </div>
              <div class="acciones">
                @if (otros(f.p).length === 0 && distintos(f.p).length > 0) {
                  <a class="accion" [routerLink]="['/publicaciones', f.p.slugId]" [queryParams]="desde() ? { desde: desde() } : null" [attr.aria-label]="enlaceMedia(f.p) + ' de ' + f.p.titulo">{{ enlaceMedia(f.p) }}</a>
                } @else if (otros(f.p).length === 0) {
                  <span class="sin-archivos">Sin archivos</span>
                } @else if (otros(f.p).length === 1) {
                  @if (visible(otros(f.p)[0])) {
                    <button type="button" class="accion principal" [attr.aria-label]="'Ver ' + nombre(otros(f.p)[0])" (click)="ver(f.p, otros(f.p)[0], $event)">Ver</button>
                  }
                  <a class="accion" [href]="urlDescarga(f.p, otros(f.p)[0])" download [attr.aria-label]="'Descargar ' + nombre(otros(f.p)[0])">Descargar</a>
                } @else {
                  <a class="accion principal" [routerLink]="['/publicaciones', f.p.slugId]" [queryParams]="desde() ? { desde: desde() } : null" [attr.aria-label]="'Abrir ' + f.p.titulo + ', ' + otros(f.p).length + ' archivos'">Abrir</a>
                }
              </div>
            </li>
          }
        </ul>
      </section>
    }
    @if (visor(); as v) {
      <app-visor-documento [contexto]="v.contexto" [origen]="v.origen" (cerrado)="visor.set(null)" />
    }
  `,
})
export class ListaDocumentos {
  private readonly servicio = inject(PublicoService);

  readonly items = input.required<PublicacionPublicaResumen[]>();
  /** Ruta de la lista con sus filtros; la ficha la usa para volver sin perderlos. */
  readonly desde = input<string | null>(null);
  /** Nombre de la categoría de la página; con él se acorta un prefijo repetido en el título. Sin él, títulos completos. */
  readonly seccion = input<string | null>(null);

  protected readonly visor = signal<{ contexto: ContextoVisor; origen: HTMLElement | null } | null>(null);

  protected readonly grupos = computed<GrupoVista[]>(() =>
    agruparPorAnio(this.items()).map((g) => {
      const cortos = g.items.map((p) => nombreFila(p.titulo, this.seccion(), g.anio));
      // Dos filas con el mismo nombre corto ya no se distinguen: ahí se usa el título completo.
      const repetidos = new Set(cortos.filter((n, i) => cortos.indexOf(n) !== i));
      return {
        anio: g.anio,
        filas: g.items.map((p, i) => ({ p, nombre: repetidos.has(cortos[i]) ? p.titulo : cortos[i], datos: this.datos(p) })),
      };
    }),
  );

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

  /** Línea de datos de la fila: período (mes en palabras), tipo, fecha del documento y dependencia, solo lo que existe. */
  private datos(p: PublicacionPublicaResumen): string {
    const partes = [capitalizar(periodoDentroDelAnio(p)), p.tipoDocumento ? etiquetaTipoDocumento(p.tipoDocumento) : ''].filter((x) => x && !x.startsWith('Sin '));
    // La fecha del documento solo se repite en la fila cuando no hay período; la dependencia queda en la ficha.
    if (p.fechaDocumento && !p.tipoPeriodo) partes.push(`Documento del ${fechaDocumentoTexto(p.fechaDocumento, p.anioPeriodo)}`);
    // Fuera de una categoría (índice, búsqueda) la fila dice a cuál pertenece.
    if (!this.seccion()) { const m = p.modulos.find((x) => x.slug !== SECCION_NOTICIAS); if (m) partes.push(m.nombre); }
    return partes.filter((x) => !!x).join(', ');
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
