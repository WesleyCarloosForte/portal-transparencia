import { ChangeDetectionStrategy, Component, ElementRef, computed, effect, inject, input, output, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { FiltrosPublicos } from '../models/filtros-publicos';
import { ValoresFiltrosDocumentos } from '../models/valores-filtros-documentos';
import { nombreMes } from '../util/fecha-documento';
import { etiquetaTipoDocumento } from '../util/tipo-documento';
import { IconoSitio } from './icono-sitio';

interface OpcionVista {
  valor: string;
  /** Texto con la cantidad, para las listas desplegables. */
  texto: string;
  nombre: string;
  total: number;
}

const capitalizar = (t: string): string => t.charAt(0).toUpperCase() + t.slice(1);

/**
 * Filtros de documentos: buscador y botón "Filtros" (con la cantidad de filtros activos) que abre un panel con Año, Mes,
 * Sección y Tipo. En pantallas chicas el panel sube desde abajo; en PC cuelga del botón. Solo ofrece opciones con
 * documentos (y su cantidad); el valor elegido aparece siempre, incluso con "0", para poder verlo y quitarlo.
 * Con `accesos` (páginas de una categoría) el Año va como tira de botones siempre visible y el Tipo como botones con
 * aria-pressed; los parámetros de URL son los mismos. Los filtros activos se ven como botones que los quitan.
 */
@Component({
  selector: 'app-filtros-documentos',
  imports: [FormsModule, IconoSitio],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '(document:click)': 'alHacerClic($event)', '(document:keydown.escape)': 'alEscape()' },
  styles: `
    :host { display: block; margin: 0; }
    [hidden] { display: none !important; }
    .zona { position: relative; }
    .herr { display: flex; gap: var(--sp-2); align-items: stretch; }
    .campo { position: relative; flex: 1; min-width: 0; max-width: 30rem; }
    .campo app-icono-sitio { position: absolute; left: .875rem; top: .875rem; color: var(--color-texto-suave); pointer-events: none; }
    .campo input { width: 100%; height: var(--alto-control); padding: 0 var(--sp-4) 0 2.75rem; }
    .campo input::placeholder { color: var(--color-texto-suave); opacity: 1; }
    .btn-buscar { flex: none; }
    .btn-filtros { flex: none; display: inline-flex; align-items: center; gap: var(--sp-2); height: var(--alto-control); min-width: var(--alto-control); padding: 0 var(--sp-4); font: inherit; font-weight: 600; color: var(--color-primario); background: #fff; border: 1px solid var(--color-borde); border-radius: var(--radio); cursor: pointer; }
    .btn-filtros[aria-expanded='true'] { border-color: var(--color-primario); background: var(--color-superficie); }
    .num { display: inline-grid; place-items: center; min-width: 1.375rem; height: 1.375rem; padding: 0 .375rem; font-size: .8125rem; font-weight: 600; color: #fff; background: var(--color-primario); border-radius: 99px; }
    .velo { position: fixed; inset: 0; z-index: 30; background: rgba(20, 61, 47, .45); }
    .hoja { position: fixed; left: 0; right: 0; bottom: 0; z-index: 31; max-height: 85vh; overflow-y: auto; padding: var(--sp-5) var(--margen-pagina); background: #fff; border-radius: 1rem 1rem 0 0; }
    .hoja h2 { margin: 0 0 var(--sp-2); }
    .grupo { margin: 0 0 var(--sp-4); }
    .grupo label, .grupo .etiqueta { display: block; margin: 0 0 var(--sp-1); font-size: var(--fs-chico); font-weight: 600; color: var(--color-texto-suave); }
    .grupo select { width: 100%; max-width: 100%; }
    .chips { display: flex; flex-wrap: wrap; gap: var(--sp-2); }
    .chip { min-height: var(--alto-toque); padding: 0 var(--sp-4); font: inherit; color: var(--color-texto); background: #fff; border: 1px solid var(--color-borde); border-radius: 99px; cursor: pointer; }
    .chip:hover { border-color: var(--color-primario); }
    .chip[aria-pressed='true'] { background: var(--color-primario); border-color: var(--color-primario); color: #fff; font-weight: 600; }
    .pie-hoja { display: flex; align-items: center; flex-wrap: wrap; gap: var(--sp-4); margin-top: var(--sp-2); }
    .link-btn { min-height: var(--alto-toque); padding: 0 var(--sp-1); font: inherit; font-weight: 600; color: var(--color-primario); background: none; border: 0; text-decoration: underline; text-underline-offset: 3px; cursor: pointer; }
    .link-btn:disabled { color: var(--color-texto-suave); cursor: default; text-decoration: none; }
    @media (min-width: 45rem) {
      .velo { display: none; }
      .hoja { position: absolute; left: 0; right: auto; bottom: auto; top: calc(var(--alto-control) + var(--sp-2)); width: 28rem; max-width: 100%; max-height: none; padding: var(--sp-4) var(--sp-5); border: 1px solid var(--color-borde); border-radius: var(--radio); }
    }
    /* Tira de años: desliza de lado en móvil, sin barra visible. */
    .anios { display: flex; gap: var(--sp-1); overflow-x: auto; margin: var(--sp-5) calc(var(--margen-pagina) * -1) 0; padding: 0 var(--margen-pagina); border-bottom: 1px solid var(--color-borde-suave); scrollbar-width: none; }
    .anios::-webkit-scrollbar { display: none; }
    .anios button { flex: none; min-height: 3rem; padding: 0 var(--sp-4); font: inherit; font-size: 1.125rem; font-variant-numeric: tabular-nums; color: var(--color-texto-suave); background: none; border: 0; border-bottom: 3px solid transparent; margin-bottom: -1px; cursor: pointer; }
    .anios button:first-child { padding-left: 0; }
    .anios button:hover { color: var(--color-profundo); }
    .anios button[aria-pressed='true'] { color: var(--color-profundo); font-weight: 600; border-bottom-color: var(--color-primario); }
    @media (min-width: 69rem) { .anios { margin-left: 0; margin-right: 0; padding: 0; } }
    .activos { display: flex; flex-wrap: wrap; gap: var(--sp-2); margin-top: var(--sp-4); }
    .activos button { display: inline-flex; align-items: center; gap: var(--sp-2); min-height: var(--alto-toque); padding: 0 var(--sp-2) 0 var(--sp-4); font: inherit; color: var(--color-texto); background: #fff; border: 1px solid var(--color-borde); border-radius: 99px; cursor: pointer; }
    .activos button app-icono-sitio { width: 1rem; }
    .resumen { margin: var(--sp-4) 0 0; color: var(--color-texto-suave); font-size: var(--fs-chico); }
    .aviso { color: var(--color-texto-suave); }
    @media (max-width: 30rem) { .btn-buscar { display: none; } }
  `,
  template: `
    <div class="zona" role="search" aria-label="Buscar documentos">
      <form class="herr" (submit)="buscar($event)">
        <div class="campo">
          <app-icono-sitio nombre="buscar" />
          <label class="solo-lectores" for="f-q">Buscar por texto</label>
          <input id="f-q" name="q" type="search" autocomplete="off" placeholder="Buscar" [ngModel]="texto()" (ngModelChange)="texto.set($event)" />
        </div>
        <button type="submit" class="btn btn-primario btn-buscar">Buscar</button>
        <button #botonFiltros type="button" class="btn-filtros" aria-controls="panel-filtros" [attr.aria-expanded]="abierto()" (click)="alternar()">
          Filtros @if (activos() > 0) { <span class="num">{{ activos() }}<span class="solo-lectores"> activos</span></span> }
        </button>
      </form>
      @if (abierto()) { <div class="velo" (click)="cerrar()" aria-hidden="true"></div> }
      <div #hoja id="panel-filtros" class="hoja" role="group" aria-labelledby="hoja-t" [hidden]="!abierto()">
        <h2 id="hoja-t">Filtros</h2>
        @if (!accesos()) {
          <div class="grupo">
            <label for="f-anio">Año</label>
            <select id="f-anio" [ngModel]="valores().anio" (ngModelChange)="elegir('anio', $event)">
              <option value="">Todos los años</option>
              @for (o of anios(); track o.valor) { <option [value]="o.valor">{{ o.texto }}</option> }
            </select>
          </div>
        }
        <div class="grupo">
          <label for="f-mes">Mes</label>
          <select id="f-mes" [ngModel]="valores().mes" (ngModelChange)="elegir('mes', $event)">
            <option value="">Todos los meses</option>
            @for (o of meses(); track o.valor) { <option [value]="o.valor">{{ o.texto }}</option> }
          </select>
        </div>
        @if (mostrarSeccion()) {
          <div class="grupo">
            <label for="f-seccion">Sección</label>
            <select id="f-seccion" [ngModel]="valores().seccion" (ngModelChange)="elegir('seccion', $event)">
              <option value="">Todas las secciones</option>
              @for (o of secciones(); track o.valor) { <option [value]="o.valor">{{ o.texto }}</option> }
            </select>
          </div>
        }
        @if (!accesos()) {
          <div class="grupo">
            <label for="f-tipo">Tipo de documento</label>
            <select id="f-tipo" [ngModel]="valores().tipo" (ngModelChange)="elegir('tipo', $event)">
              <option value="">Todos los tipos</option>
              @for (o of tipos(); track o.valor) { <option [value]="o.valor">{{ o.texto }}</option> }
            </select>
          </div>
        } @else if (tipos().length > 0) {
          <div class="grupo" role="group" aria-labelledby="g-tipo">
            <span class="etiqueta" id="g-tipo">Tipo de documento</span>
            <div class="chips">
              <button type="button" class="chip" [attr.aria-pressed]="!valores().tipo" (click)="elegir('tipo', '')">Todos</button>
              @for (o of tipos(); track o.valor) {
                <button type="button" class="chip" [attr.aria-pressed]="o.valor === valores().tipo" (click)="elegir('tipo', o.valor === valores().tipo ? '' : o.valor)">{{ o.texto }}</button>
              }
            </div>
          </div>
        }
        @if (errorOpciones()) { <p class="aviso" role="status">No se pudieron cargar las opciones de los filtros.</p> }
        <div class="pie-hoja">
          <button type="button" class="btn btn-primario" (click)="cerrar(true)">{{ total() === null ? 'Ver documentos' : 'Ver ' + total() + (total() === 1 ? ' documento' : ' documentos') }}</button>
          <button type="button" class="link-btn" (click)="limpiar.emit()" [disabled]="activos() === 0 && !valores().q">Limpiar filtros</button>
        </div>
      </div>
    </div>

    @if (accesos() && anios().length > 0) {
      <div class="anios" role="group" aria-label="Año">
        <button type="button" [attr.aria-pressed]="!valores().anio" (click)="elegir('anio', '')">Todos</button>
        @for (o of anios(); track o.valor) {
          <button type="button" [attr.aria-pressed]="o.valor === valores().anio" (click)="elegir('anio', o.valor === valores().anio ? '' : o.valor)">{{ o.nombre }}<span class="solo-lectores"> ({{ o.total }})</span></button>
        }
      </div>
    }

    @if (chipsActivos().length > 0) {
      <div class="activos" role="group" aria-label="Filtros activos">
        @for (c of chipsActivos(); track c.campo) {
          <button type="button" [attr.aria-label]="'Quitar filtro ' + c.texto" (click)="elegir(c.campo, '')">{{ c.texto }}<app-icono-sitio nombre="cerrar" /></button>
        }
      </div>
    }
    @if (total() !== null) { <p class="resumen" role="status">{{ total() }} {{ total() === 1 ? 'documento' : 'documentos' }}</p> }
  `,
})
export class FiltrosDocumentos {
  readonly valores = input.required<ValoresFiltrosDocumentos>();
  readonly opciones = input<FiltrosPublicos | null>(null);
  readonly mostrarSeccion = input(true);
  /** Año como tira de botones y Tipo como botones, en vez de listas. */
  readonly accesos = input(false);
  readonly total = input<number | null>(null);
  readonly errorOpciones = input(false);

  /** Emite todos los valores (con el texto escrito) cuando se busca o se elige una opción. */
  readonly cambiar = output<ValoresFiltrosDocumentos>();
  readonly limpiar = output<void>();

  private readonly botonFiltros = viewChild<ElementRef<HTMLButtonElement>>('botonFiltros');
  private readonly anfitrion = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly hoja = viewChild<ElementRef<HTMLElement>>('hoja');

  protected readonly texto = signal('');
  protected readonly abierto = signal(false);

  /** Filtros aplicados (sin el texto buscado). */
  protected readonly activos = computed(() => {
    const v = this.valores();
    return [v.anio, v.mes, this.mostrarSeccion() ? v.seccion : '', v.tipo].filter((x) => !!x).length;
  });

  protected readonly anios = computed(() => this.vista(this.opciones()?.anios.map((o) => ({ valor: String(o.valor), texto: `${o.valor} (${o.total})`, nombre: String(o.valor), total: o.total })), this.valores().anio, (v) => v));
  protected readonly meses = computed(() => this.vista(this.opciones()?.meses.map((o) => ({ valor: String(o.valor), texto: `${capitalizar(nombreMes(o.valor))} (${o.total})`, nombre: capitalizar(nombreMes(o.valor)), total: o.total })), this.valores().mes, (v) => capitalizar(nombreMes(Number(v))) || v));
  protected readonly secciones = computed(() => this.vista(this.opciones()?.secciones.map((o) => ({ valor: o.slug, texto: `${o.nombre} (${o.total})`, nombre: o.nombre, total: o.total })), this.valores().seccion, (v) => v));
  protected readonly tipos = computed(() => this.vista(this.opciones()?.tipos.map((o) => ({ valor: o.valor, texto: `${etiquetaTipoDocumento(o.valor)} (${o.total})`, nombre: etiquetaTipoDocumento(o.valor), total: o.total })), this.valores().tipo, etiquetaTipoDocumento));

  /** Filtros elegidos, cada uno con su texto, para mostrarlos y quitarlos de a uno. El año ya se ve en la tira si hay accesos. */
  protected readonly chipsActivos = computed(() => {
    const v = this.valores();
    const nombre = (lista: OpcionVista[], valor: string) => lista.find((o) => o.valor === valor)?.nombre ?? valor;
    const chips: { campo: 'anio' | 'mes' | 'seccion' | 'tipo'; texto: string }[] = [];
    if (v.anio && !this.accesos()) chips.push({ campo: 'anio', texto: `Año: ${v.anio}` });
    if (v.mes) chips.push({ campo: 'mes', texto: `Mes: ${nombre(this.meses(), v.mes)}` });
    if (v.seccion && this.mostrarSeccion()) chips.push({ campo: 'seccion', texto: `Sección: ${nombre(this.secciones(), v.seccion)}` });
    if (v.tipo) chips.push({ campo: 'tipo', texto: `Tipo: ${nombre(this.tipos(), v.tipo)}` });
    return chips;
  });

  constructor() {
    // El texto escrito sigue a la URL cuando esta cambia (por ejemplo, al limpiar).
    effect(() => this.texto.set(this.valores().q));
  }

  /** Agrega el valor elegido si la API ya no lo trae (sin documentos), para que se vea y se pueda quitar. */
  private vista(opciones: OpcionVista[] | undefined, actual: string, etiqueta: (v: string) => string): OpcionVista[] {
    const lista = opciones ?? [];
    if (actual && !lista.some((o) => o.valor === actual)) return [{ valor: actual, texto: `${etiqueta(actual)} (0)`, nombre: etiqueta(actual), total: 0 }, ...lista];
    return lista;
  }

  protected alternar(): void {
    if (this.abierto()) { this.cerrar(true); return; }
    this.abierto.set(true);
    setTimeout(() => this.hoja()?.nativeElement.querySelector<HTMLElement>('select, button.chip')?.focus());
  }

  /** Cierra el panel; con `devolverFoco` el foco vuelve al botón Filtros. */
  protected cerrar(devolverFoco = false): void {
    this.abierto.set(false);
    if (devolverFoco) this.botonFiltros()?.nativeElement.focus();
  }

  /** En PC, un clic fuera del componente cierra el panel (en móvil lo hace el velo). */
  protected alHacerClic(ev: Event): void {
    if (this.abierto() && !this.anfitrion.nativeElement.contains(ev.target as Node)) this.abierto.set(false);
  }

  protected alEscape(): void {
    if (this.abierto()) this.cerrar(true);
  }

  protected buscar(ev: Event): void {
    ev.preventDefault();
    this.cambiar.emit({ ...this.valores(), q: this.texto().trim() });
  }

  protected elegir(campo: 'anio' | 'mes' | 'seccion' | 'tipo', valor: string): void {
    this.cambiar.emit({ ...this.valores(), q: this.texto().trim(), [campo]: valor ?? '' });
  }
}
