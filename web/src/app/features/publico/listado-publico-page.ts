import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import { mensajeDeError } from '../../core/http/mensaje-de-error';
import { FiltrosPublicos } from '../../shared/models/filtros-publicos';
import { ModuloLetraPublica } from '../../shared/models/modulo-letra-publica';
import { PagedResult } from '../../shared/models/paged-result';
import { PublicacionPublicaResumen } from '../../shared/models/publicacion-publica-resumen';
import { ValoresFiltrosDocumentos } from '../../shared/models/valores-filtros-documentos';
import { CategoriasRelacionadas } from '../../shared/ui/categorias-relacionadas';
import { FiltrosDocumentos } from '../../shared/ui/filtros-documentos';
import { ListaDocumentos } from '../../shared/ui/lista-documentos';
import { IconoSitio } from '../../shared/ui/icono-sitio';
import { Paginador } from '../../shared/ui/paginador';
import { buscarNodo } from '../../shared/util/arbol-modulos';
import { columnasTransparencia } from '../../shared/util/columnas-transparencia';
import { rutaSeccion } from '../../shared/util/ruta-seccion';
import { SECCION_NOTICIAS } from '../home/portada-noticias';
import { ModulosPublicos } from './modulos-publicos';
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
  imports: [NgTemplateOutlet, RouterLink, Paginador, FiltrosDocumentos, ListaDocumentos, CategoriasRelacionadas, IconoSitio],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .intro { max-width: 46rem; margin: 0 0 var(--sp-4); color: var(--color-texto-suave); }
    .grupos { display: grid; gap: var(--sp-6); margin-top: var(--sp-6); }
    @media (min-width: 56rem) { .grupos { grid-template-columns: repeat(3, minmax(0, 1fr)); gap: var(--sp-8); margin-top: var(--sp-7); } }
    .grupo h2 { margin: 0 0 var(--sp-2); }
    .grupo h2 a { color: var(--color-profundo); text-decoration: none; }
    .grupo h2 a:hover { text-decoration: underline; }
    .grupo ul { list-style: none; margin: 0; padding: 0; }
    .grupo li { border-bottom: 1px solid var(--color-borde-suave); }
    .grupo li:last-child { border-bottom: 0; }
    .grupo li a { display: flex; justify-content: space-between; align-items: center; gap: var(--sp-4); min-height: 3.25rem; padding: var(--sp-2) 0; color: var(--color-texto); text-decoration: none; overflow-wrap: anywhere; }
    .grupo li a:hover span:first-child { text-decoration: underline; }
    .cuenta { flex: none; font-size: .9375rem; color: var(--color-texto-suave); font-variant-numeric: tabular-nums; }
    .resultados { margin-top: var(--sp-8); }
    .resultados.sin-grupos { margin-top: var(--sp-5); }
    .cat-grid { display: grid; grid-template-columns: minmax(0, 1fr); gap: var(--sp-7); }
    .lateral { border-top: 1px solid var(--color-borde-suave); padding-top: var(--sp-5); }
    @media (min-width: 60rem) { .cat-grid { grid-template-columns: minmax(0, 1fr) 15rem; gap: var(--sp-8); } .lateral { position: sticky; top: var(--sp-5); align-self: start; border-top: 0; padding-top: 0; } }
    .hijas { margin-bottom: var(--sp-5); max-width: 36rem; }
    .reintentar { margin-top: var(--sp-3); }
    .seccion-letra { margin-top: var(--sp-6); }
    .titulo-letra { display: flex; flex-wrap: wrap; align-items: baseline; gap: var(--sp-2) var(--sp-3); margin: 0 0 var(--sp-3); font-size: 1.25rem; color: var(--color-profundo); }
    .inciso-tag { font-size: .8125rem; font-weight: 600; color: var(--color-texto-suave); background: var(--color-fondo-suave, #f3f4f6); padding: .125rem .5rem; border-radius: .25rem; white-space: nowrap; }
    .incisos-vacios { margin-top: var(--sp-6); padding: var(--sp-3) var(--sp-4); border: 1px solid var(--color-borde-suave); border-radius: var(--radio, .375rem); background: var(--color-fondo-suave, #f9fafb); }
    .incisos-vacios summary { cursor: pointer; font-weight: 500; color: var(--color-texto-suave); }
    .incisos-vacios ul { margin: var(--sp-3) 0 0; padding-left: var(--sp-5); display: grid; gap: var(--sp-2); color: var(--color-texto-suave); font-size: .9375rem; }
  `,
  template: `
    <main id="contenido" tabindex="-1" class="contenedor">
      @if (esIndice()) {
        <h1>Transparencia</h1>
        <app-filtros-documentos
          [valores]="valores()"
          [opciones]="opciones()"
          [mostrarSeccion]="true"
          [accesos]="false"
          [total]="cargando() || error() ? null : (datos()?.total ?? null)"
          [errorOpciones]="errorOpciones()"
          (cambiar)="aplicar($event)"
          (limpiar)="limpiar()"
        />
        @if (mostrarGrupos() && columnas().length > 0) {
          <nav class="grupos" aria-label="Categorías de transparencia">
            @for (c of columnas(); track c.grupo?.id ?? 'otras') {
              <section class="grupo" [attr.aria-labelledby]="'g-' + ($index)">
                <h2 [id]="'g-' + $index">
                  @if (c.grupo; as g) { <a [routerLink]="ruta(g.slug)">{{ g.nombre }}</a> } @else { Otras secciones }
                </h2>
                <ul>
                  @for (m of c.categorias; track m.id) {
                    <li>
                      <a [routerLink]="ruta(m.slug)">
                        <span>{{ m.nombre }}</span>
                        @if (m.totalPublicaciones !== undefined) { <span class="cuenta" [attr.aria-label]="cantidad(m.totalPublicaciones)">{{ m.totalPublicaciones }}</span> }
                      </a>
                    </li>
                  }
                </ul>
              </section>
            }
          </nav>
        }
        <section class="resultados" [class.sin-grupos]="!mostrarGrupos() || columnas().length === 0" aria-labelledby="t-resultados">
          <h2 id="t-resultados" [class.solo-lectores]="hayFiltros()">{{ hayFiltros() ? 'Resultados' : 'Últimos documentos' }}</h2>
          <ng-container *ngTemplateOutlet="lista" />
        </section>
      } @else {
        <a class="volver" [routerLink]="volver().ruta"><app-icono-sitio nombre="atras" />{{ volver().nombre }}</a>
        <h1>{{ tituloMostrado() }}</h1>
        @if (descripcion()) { <p class="intro">{{ descripcion() }}</p> }
        <div class="cat-grid">
          <div>
            <div class="hijas"><app-categorias-relacionadas [nodo]="nodo()" modo="hijas" /></div>
            <app-filtros-documentos
              [valores]="valores()"
              [opciones]="opciones()"
              [mostrarSeccion]="false"
              [accesos]="true"
              [total]="cargando() || error() ? null : (datos()?.total ?? null)"
              [errorOpciones]="errorOpciones()"
              (cambiar)="aplicar($event)"
              (limpiar)="limpiar()"
            />
            @if (tieneLetras()) {
              @if (cargando()) {
                <p role="status" class="vacio">Cargando...</p>
              } @else if (error()) {
                <p class="alerta alerta-error" role="alert">{{ error() }}</p>
                <button type="button" class="btn btn-secundario reintentar" (click)="cargar()">Reintentar</button>
              } @else if (datos(); as d) {
                @if (d.items.length === 0) {
                  <div class="vacio">
                    <p role="status">No hay publicaciones que coincidan con la búsqueda.</p>
                    @if (hayFiltros()) { <button type="button" class="btn btn-secundario" (click)="limpiar()">Quitar los filtros</button> }
                  </div>
                } @else {
                  @for (s of seccionesLetras(); track s.letra.id) {
                    <section class="seccion-letra" [attr.aria-labelledby]="'letra-' + s.letra.letra">
                      <h2 [id]="'letra-' + s.letra.letra" class="titulo-letra">
                        <span>{{ s.letra.titulo }}</span>
                        <small class="inciso-tag">Inciso {{ s.letra.letra }}</small>
                      </h2>
                      <app-lista-documentos [items]="s.items" [desde]="desde()" [seccion]="tituloMostrado()" />
                    </section>
                  }
                  @if (otrosDocumentos().length > 0) {
                    <section class="seccion-letra" aria-labelledby="letra-otros">
                      <h2 id="letra-otros" class="titulo-letra">Otros documentos de la ley</h2>
                      <app-lista-documentos [items]="otrosDocumentos()" [desde]="desde()" [seccion]="tituloMostrado()" />
                    </section>
                  }
                }
                @if (letrasVacias().length > 0) {
                  <details class="incisos-vacios">
                    <summary>Incisos sin documentos registrados ({{ letrasVacias().length }})</summary>
                    <ul>
                      @for (l of letrasVacias(); track l.id) {
                        <li><strong>Inciso {{ l.letra }}:</strong> {{ l.titulo }}</li>
                      }
                    </ul>
                  </details>
                }
              }
            } @else {
              <ng-container *ngTemplateOutlet="lista" />
            }
          </div>
          <aside class="lateral" aria-label="Otras categorías"><app-categorias-relacionadas [nodo]="nodo()" modo="hermanas" /></aside>
        </div>
      }
    </main>

    <ng-template #lista>
      @if (cargando()) {
        <p role="status" class="vacio">Cargando...</p>
      } @else if (error()) {
        <p class="alerta alerta-error" role="alert">{{ error() }}</p>
        <button type="button" class="btn btn-secundario reintentar" (click)="cargar()">Reintentar</button>
      } @else if (datos(); as d) {
        @if (d.items.length === 0) {
          <div class="vacio">
            <p role="status">No hay publicaciones que coincidan con la búsqueda.</p>
            @if (hayFiltros()) { <button type="button" class="btn btn-secundario" (click)="limpiar()">Quitar los filtros</button> }
          </div>
        } @else {
          <app-lista-documentos [items]="d.items" [desde]="desde()" [seccion]="esIndice() ? null : tituloMostrado()" />
          <app-paginador [pagina]="d.pagina" [tamano]="d.tamano" [total]="d.total" (cambiar)="irAPagina($event)" />
        }
      }
    </ng-template>
  `,
})
export class ListadoPublicoPage {
  private readonly servicio = inject(PublicoService);
  private readonly router = inject(Router);
  private readonly modulos = inject(ModulosPublicos);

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
  private readonly nombreModulo = signal<string | null>(null);
  private readonly descripcionModulo = signal<string | null>(null);
  private readonly letrasModulo = signal<ModuloLetraPublica[]>([]);
  private peticion = 0;
  private peticionModulo = 0;
  private peticionOpciones = 0;

  protected readonly esIndice = computed(() => !this.slug());
  protected readonly columnas = computed(() => columnasTransparencia(this.modulos.arbol()));
  /** Nodo del árbol de la sección fija (grupo o categoría); null mientras carga o si la API falla. */
  protected readonly nodo = computed(() => (this.slug() ? buscarNodo(this.modulos.arbol(), this.slug()) : null));
  /** Destino del enlace "volver": el grupo de la categoría o, si no hay, el índice de Transparencia. */
  protected readonly volver = computed(() => {
    const p = this.nodo()?.padre;
    return p ? { ruta: rutaSeccion(p.slug), nombre: p.nombre } : { ruta: '/transparencia', nombre: 'Transparencia' };
  });
  protected readonly tituloMostrado = computed(() => this.nombreModulo() ?? this.nodo()?.nombre ?? (this.titulo() || 'Publicaciones'));
  protected readonly descripcion = computed(() => this.descripcionModulo() ?? this.nodo()?.descripcion ?? null);
  protected readonly tieneLetras = computed(() => this.letrasModulo().length > 0);
  protected readonly seccionesLetras = computed(() => {
    const slug = this.slug();
    const items = this.datos()?.items ?? [];
    return [...this.letrasModulo()]
      .sort((a, b) => a.orden - b.orden || a.letra.localeCompare(b.letra))
      .map((letra) => ({
        letra,
        items: items.filter((p) => p.letras?.some((pl) => pl.moduloSlug === slug && pl.letra === letra.letra)),
      }))
      .filter((s) => s.items.length > 0);
  });
  protected readonly otrosDocumentos = computed(() => {
    const slug = this.slug();
    const items = this.datos()?.items ?? [];
    return items.filter((p) => !p.letras?.some((pl) => pl.moduloSlug === slug));
  });
  protected readonly letrasVacias = computed(() =>
    [...this.letrasModulo()]
      .filter((l) => l.totalPublicaciones === 0)
      .sort((a, b) => a.orden - b.orden || a.letra.localeCompare(b.letra)),
  );
  protected readonly paginaActual = computed(() => aNumero(this.pagina()) ?? 1);
  protected readonly valores = computed<ValoresFiltrosDocumentos>(() => ({
    q: this.q() ?? '',
    anio: this.anio() ?? '',
    mes: this.mes() ?? '',
    seccion: this.esIndice() ? (this.seccion() ?? '') : '',
    tipo: this.tipo() ?? '',
  }));
  protected readonly hayFiltros = computed(() => Object.values(this.valores()).some((v) => v.trim() !== ''));
  /** Las categorías se muestran en el índice sin búsqueda ni filtros y en la primera página. */
  protected readonly mostrarGrupos = computed(() => this.esIndice() && !this.hayFiltros() && this.paginaActual() === 1);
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
    this.modulos.cargar();
    effect(() => {
      // En /transparencia/:slug el título sale de la sección; en /nominas viene de la ruta.
      const slug = this.slug();
      this.nombreModulo.set(null);
      this.descripcionModulo.set(null);
      this.letrasModulo.set([]);
      const turnoModulo = ++this.peticionModulo;
      if (slug) {
        this.servicio.modulo(slug).subscribe({
          next: (m) => { if (turnoModulo !== this.peticionModulo) return; if (!this.titulo() || this.titulo() === 'Publicaciones') this.nombreModulo.set(m.nombre); this.descripcionModulo.set(m.descripcion); this.letrasModulo.set(m.letras ?? []); },
          error: () => undefined,
        });
      }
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
      const turnoOpciones = ++this.peticionOpciones;
      this.servicio
        .filtros({ q: v.q, moduloSlug: this.moduloConsulta(), excluirModuloSlug: this.excluirConsulta(), anioPeriodo: aNumero(v.anio), mes: aNumero(v.mes), tipoDocumento: v.tipo || undefined })
        .subscribe({
          next: (f) => { if (turnoOpciones === this.peticionOpciones) this.opciones.set(f); },
          error: () => { if (turnoOpciones !== this.peticionOpciones) return; this.opciones.set(null); this.errorOpciones.set(true); },
        });
    });
  }

  protected ruta(slug: string): string {
    return rutaSeccion(slug);
  }

  protected cantidad(n: number): string {
    return `${n} ${n === 1 ? 'documento' : 'documentos'}`;
  }

  protected cargar(): void {
    const turno = ++this.peticion;
    const v = this.valores();
    this.cargando.set(true);
    this.error.set(null);
    this.servicio
      .publicaciones({
        pagina: this.tieneLetras() ? 1 : this.paginaActual(),
        tamano: this.tieneLetras() ? 200 : TAMANO,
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
