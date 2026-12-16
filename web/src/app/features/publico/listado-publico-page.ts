import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { mensajeDeError } from '../../core/http/mensaje-de-error';
import { FiltrosPublicos } from '../../shared/models/filtros-publicos';
import { ModuloPublico } from '../../shared/models/modulo-publico';
import { PagedResult } from '../../shared/models/paged-result';
import { PublicacionPublicaResumen } from '../../shared/models/publicacion-publica-resumen';
import { ValoresFiltrosDocumentos } from '../../shared/models/valores-filtros-documentos';
import { FiltrosDocumentos } from '../../shared/ui/filtros-documentos';
import { ListaDocumentos } from '../../shared/ui/lista-documentos';
import { Paginador } from '../../shared/ui/paginador';
import { rutaSeccion } from '../../shared/util/ruta-seccion';
import { SECCION_NOTICIAS } from '../home/portada-noticias';
import { PublicoService } from './publico.service';

const TAMANO = 20;

const aNumero = (v: string | undefined): number | null => {
  if (v === undefined || v.trim() === '') return null;
  const n = Number(v);
  return Number.isInteger(n) && n > 0 ? n : null;
};

/**
 * Documentos públicos con filtros. Una sola pantalla para tres rutas:
 * /transparencia (índice: sin sección fija, con filtro Sección y acceso a las secciones), /nominas y /transparencia/:slug (sección fija).
 * Los filtros viven en la URL (q, anio, mes, seccion, tipo, pagina) y llegan como inputs por withComponentInputBinding.
 */
@Component({
  selector: 'app-listado-publico-page',
  imports: [RouterLink, Paginador, FiltrosDocumentos, ListaDocumentos],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .intro { max-width: 46rem; margin: 0 0 .5rem; color: var(--color-texto-suave); }
    .secciones { list-style: none; padding: 0; margin: 1rem 0 1.5rem; display: grid; grid-template-columns: repeat(auto-fill, minmax(min(15rem, 100%), 1fr)); gap: .6rem; }
    .secciones a { display: block; height: 100%; padding: .65rem .9rem; border: 1px solid var(--color-borde-suave); border-radius: var(--radio); background: #fff; font-weight: 600; text-decoration: none; color: var(--color-profundo); overflow-wrap: anywhere; }
    .secciones a:hover { background: var(--color-superficie); border-color: var(--color-primario); }
    h2.sub { margin-top: 1.5rem; font-size: 1.15rem; }
    .vacio { padding: 1rem 0; }
  `,
  template: `
    <main id="contenido" tabindex="-1" class="contenedor">
      @if (esIndice()) {
        <h1>Transparencia</h1>
        <p class="intro">Documentos públicos del municipio. Busque por texto o filtre por año, mes, sección y tipo de documento.</p>
        @if (modulos().length > 0) {
          <nav aria-label="Secciones de transparencia">
            <h2 class="sub">Secciones</h2>
            <ul class="secciones">
              @for (m of modulos(); track m.slug) {
                <li><a [routerLink]="ruta(m.slug)">{{ m.nombre }}</a></li>
              }
            </ul>
          </nav>
        }
        <h2 class="sub">Todos los documentos</h2>
      } @else {
        <h1>{{ tituloMostrado() }}</h1>
        @if (descripcion()) { <p class="intro">{{ descripcion() }}</p> }
      }

      <app-filtros-documentos
        [valores]="valores()"
        [opciones]="opciones()"
        [mostrarSeccion]="esIndice()"
        [total]="cargando() || error() ? null : (datos()?.total ?? null)"
        [errorOpciones]="errorOpciones()"
        (cambiar)="aplicar($event)"
        (limpiar)="limpiar()"
      />

      @if (cargando()) {
        <p role="status">Cargando...</p>
      } @else if (error()) {
        <p class="alerta alerta-error" role="alert">{{ error() }}</p>
        <button type="button" class="btn btn-secundario" (click)="cargar()">Reintentar</button>
      } @else if (datos(); as d) {
        @if (d.items.length === 0) {
          <div class="vacio">
            <p role="status">No hay publicaciones que coincidan con la búsqueda.</p>
            @if (hayFiltros()) { <button type="button" class="btn btn-secundario" (click)="limpiar()">Quitar los filtros</button> }
          </div>
        } @else {
          <app-lista-documentos [items]="d.items" [desde]="desde()" />
          <app-paginador [pagina]="d.pagina" [tamano]="d.tamano" [total]="d.total" (cambiar)="irAPagina($event)" />
        }
      }
    </main>
  `,
})
export class ListadoPublicoPage {
  private readonly servicio = inject(PublicoService);
  private readonly router = inject(Router);

  /** Sección fija (en /nominas viene de data de la ruta; en /transparencia/:slug, del parámetro). Vacía en el índice. */
  readonly slug = input<string>('');
  readonly titulo = input<string>('Publicaciones');
  readonly q = input<string>();
  readonly anio = input<string>();
  readonly mes = input<string>();
  readonly seccion = input<string>();
  readonly tipo = input<string>();
  readonly pagina = input<string>();

  protected readonly datos = signal<PagedResult<PublicacionPublicaResumen> | null>(null);
  protected readonly cargando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly opciones = signal<FiltrosPublicos | null>(null);
  protected readonly errorOpciones = signal(false);
  protected readonly modulos = signal<ModuloPublico[]>([]);
  private readonly nombreModulo = signal<string | null>(null);
  private readonly descripcionModulo = signal<string | null>(null);
  private peticion = 0;

  protected readonly esIndice = computed(() => !this.slug());
  protected readonly tituloMostrado = computed(() => this.nombreModulo() ?? (this.titulo() || 'Publicaciones'));
  protected readonly descripcion = computed(() => this.descripcionModulo());
  protected readonly paginaActual = computed(() => aNumero(this.pagina()) ?? 1);
  protected readonly valores = computed<ValoresFiltrosDocumentos>(() => ({
    q: this.q() ?? '',
    anio: this.anio() ?? '',
    mes: this.mes() ?? '',
    seccion: this.esIndice() ? (this.seccion() ?? '') : '',
    tipo: this.tipo() ?? '',
  }));
  protected readonly hayFiltros = computed(() => Object.values(this.valores()).some((v) => v.trim() !== ''));
  /** Sección que se consulta: la fija o, en el índice, la elegida. */
  private readonly moduloConsulta = computed(() => this.slug() || this.valores().seccion || undefined);
  /** En el índice sin sección elegida, las noticias quedan fuera (tienen su propia página). */
  private readonly excluirConsulta = computed(() => (this.moduloConsulta() ? undefined : SECCION_NOTICIAS));
  /** Ruta con filtros (sin página) a la que la ficha vuelve. */
  protected readonly desde = computed(() => {
    const base = this.esIndice() ? '/transparencia' : rutaSeccion(this.slug());
    const v = this.valores();
    const p = new URLSearchParams();
    if (v.q.trim()) p.set('q', v.q.trim());
    if (v.anio) p.set('anio', v.anio);
    if (v.mes) p.set('mes', v.mes);
    if (v.seccion) p.set('seccion', v.seccion);
    if (v.tipo) p.set('tipo', v.tipo);
    if (this.paginaActual() > 1) p.set('pagina', String(this.paginaActual()));
    const qs = p.toString();
    return qs ? `${base}?${qs}` : base;
  });

  constructor() {
    effect(() => {
      // En /transparencia/:slug el título sale de la sección; en /nominas viene de la ruta.
      const slug = this.slug();
      this.nombreModulo.set(null);
      this.descripcionModulo.set(null);
      if (slug) {
        this.servicio.modulo(slug).subscribe({
          next: (m) => { if (!this.titulo() || this.titulo() === 'Publicaciones') this.nombreModulo.set(m.nombre); this.descripcionModulo.set(m.descripcion); },
          error: () => undefined,
        });
      }
    });
    effect(() => {
      if (!this.esIndice()) { this.modulos.set([]); return; }
      this.servicio.modulos().subscribe({ next: (m) => this.modulos.set(m), error: () => this.modulos.set([]) });
    });
    effect(() => {
      // La URL manda: al cambiar cualquier filtro se vuelve a cargar la lista.
      this.valores();
      this.slug();
      this.paginaActual();
      this.cargar();
    });
    effect(() => {
      // Las opciones de cada lista dependen de los demás filtros, nunca del propio.
      const v = this.valores();
      this.errorOpciones.set(false);
      this.servicio
        .filtros({ q: v.q, moduloSlug: this.moduloConsulta(), excluirModuloSlug: this.excluirConsulta(), anioPeriodo: aNumero(v.anio), mes: aNumero(v.mes), tipoDocumento: v.tipo || undefined })
        .subscribe({
          next: (f) => this.opciones.set(f),
          error: () => { this.opciones.set(null); this.errorOpciones.set(true); },
        });
    });
  }

  protected ruta(slug: string): string {
    return rutaSeccion(slug);
  }

  protected cargar(): void {
    const turno = ++this.peticion;
    const v = this.valores();
    this.cargando.set(true);
    this.error.set(null);
    this.servicio
      .publicaciones({
        pagina: this.paginaActual(),
        tamano: TAMANO,
        moduloSlug: this.moduloConsulta(),
        excluirModuloSlug: this.excluirConsulta(),
        q: v.q,
        anioPeriodo: aNumero(v.anio),
        mes: aNumero(v.mes),
        tipoDocumento: v.tipo || undefined,
      })
      .subscribe({
        next: (d) => { if (turno !== this.peticion) return; this.datos.set(d); this.cargando.set(false); },
        error: (e) => { if (turno !== this.peticion) return; this.error.set(mensajeDeError(e, 'No se pudo cargar el listado. Intente nuevamente.')); this.cargando.set(false); },
      });
  }

  protected aplicar(v: ValoresFiltrosDocumentos): void {
    this.navegar(v, 1);
  }

  protected limpiar(): void {
    this.navegar({ q: '', anio: '', mes: '', seccion: '', tipo: '' }, 1);
  }

  protected irAPagina(n: number): void {
    this.navegar(this.valores(), n);
  }

  /** Cambia solo los filtros propios en la URL (merge) y vuelve a la página 1 cuando se filtra. */
  private navegar(v: ValoresFiltrosDocumentos, pagina: number): void {
    const queryParams = {
      q: v.q.trim() || null,
      anio: aNumero(v.anio),
      mes: aNumero(v.mes),
      seccion: this.esIndice() ? v.seccion || null : null,
      tipo: v.tipo || null,
      pagina: pagina > 1 ? pagina : null,
    };
    void this.router.navigate([], { queryParams, queryParamsHandling: 'merge' });
  }
}
