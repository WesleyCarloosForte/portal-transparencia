import { ChangeDetectionStrategy, Component, computed, effect, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { FiltrosPublicos } from '../models/filtros-publicos';
import { ValoresFiltrosDocumentos } from '../models/valores-filtros-documentos';
import { nombreMes } from '../util/fecha-documento';
import { etiquetaTipoDocumento } from '../util/tipo-documento';

interface OpcionVista {
  valor: string;
  texto: string;
}

const capitalizar = (t: string): string => t.charAt(0).toUpperCase() + t.slice(1);

/**
 * Filtros de documentos: buscador con botón "Buscar" y listas de Año, Mes, Sección y Tipo con solo las opciones que tienen
 * documentos (y su cantidad). Las listas se aplican al elegir. El valor actual siempre aparece elegido, incluso si ya no
 * tiene documentos (con "0"), para poder verlo y quitarlo. En pantallas angostas las listas se pliegan.
 * Con `accesos` (páginas de una categoría) Año y Tipo se muestran como accesos directos (botones con aria-pressed) en lugar
 * de listas: un solo control por filtro, con los mismos parámetros de URL.
 */
@Component({
  selector: 'app-filtros-documentos',
  imports: [FormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; margin: 1rem 0 1.25rem; }
    .caja { background: var(--color-superficie); border: 1px solid var(--color-borde-suave); border-radius: var(--radio); padding: 1rem 1rem .25rem; }
    .busqueda { display: flex; gap: .5rem; align-items: end; margin-bottom: 1rem; }
    .busqueda .campo { flex: 1; min-width: 0; margin: 0; }
    .busqueda input { width: 100%; }
    .plegar { display: none; margin-bottom: 1rem; width: 100%; justify-content: space-between; }
    .listas { display: grid; grid-template-columns: repeat(auto-fit, minmax(min(11rem, 100%), 1fr)); gap: 0 1rem; }
    .listas select { width: 100%; max-width: 100%; }
    .accesos { display: grid; gap: .75rem; margin-bottom: 1rem; }
    .accesos .etiqueta { display: block; margin-bottom: .35rem; font-weight: 600; }
    .chips { display: flex; flex-wrap: wrap; gap: .4rem; }
    .chip { min-height: 2.5rem; padding: 0 .85rem; font: inherit; color: var(--color-primario); background: #fff; border: 1px solid var(--color-borde); border-radius: 999px; cursor: pointer; }
    .chip:hover { background: var(--color-superficie); border-color: var(--color-primario); }
    .chip[aria-pressed='true'] { background: var(--color-primario); border-color: var(--color-primario); color: var(--color-sobre-primario); font-weight: 600; }
    .pie { display: flex; flex-wrap: wrap; align-items: center; gap: .5rem 1rem; margin: 0 0 .75rem; }
    .pie p { margin: 0; font-weight: 600; }
    .aviso { color: var(--color-texto-suave); font-weight: 400; }
    @media (max-width: 47.99rem) {
      .plegar { display: inline-flex; }
      .listas:not(.abierto) { display: none; }
      .listas { grid-template-columns: minmax(0, 1fr); }
    }
    @media (max-width: 30rem) { .busqueda { flex-direction: column; align-items: stretch; } .busqueda .campo { margin-bottom: 0; } }
  `,
  template: `
    <div class="caja" role="search" aria-label="Buscar documentos">
      <form class="busqueda" (submit)="buscar($event)">
        <div class="campo">
          <label for="f-q">Buscar por texto</label>
          <input id="f-q" name="q" type="search" autocomplete="off" [ngModel]="texto()" (ngModelChange)="texto.set($event)" />
        </div>
        <button type="submit" class="btn btn-primario">Buscar</button>
      </form>

      @if (accesos()) {
        <div class="accesos">
          @if (anios().length > 0) {
            <div role="group" aria-labelledby="g-anio">
              <span class="etiqueta" id="g-anio">Año</span>
              <div class="chips">
                <button type="button" class="chip" [attr.aria-pressed]="!valores().anio" (click)="elegir('anio', '')">Todos</button>
                @for (o of anios(); track o.valor) {
                  <button type="button" class="chip" [attr.aria-pressed]="o.valor === valores().anio" (click)="elegir('anio', o.valor === valores().anio ? '' : o.valor)">{{ o.texto }}</button>
                }
              </div>
            </div>
          }
          @if (tipos().length > 0) {
            <div role="group" aria-labelledby="g-tipo">
              <span class="etiqueta" id="g-tipo">Tipo de documento</span>
              <div class="chips">
                <button type="button" class="chip" [attr.aria-pressed]="!valores().tipo" (click)="elegir('tipo', '')">Todos</button>
                @for (o of tipos(); track o.valor) {
                  <button type="button" class="chip" [attr.aria-pressed]="o.valor === valores().tipo" (click)="elegir('tipo', o.valor === valores().tipo ? '' : o.valor)">{{ o.texto }}</button>
                }
              </div>
            </div>
          }
        </div>
      }

      <button type="button" class="btn btn-secundario plegar" [attr.aria-expanded]="abierto()" aria-controls="listas-filtros" (click)="abierto.set(!abierto())">
        <span>Filtros{{ activosListas() > 0 ? ' (' + activosListas() + ')' : '' }}</span>
        <span aria-hidden="true">{{ abierto() ? '−' : '+' }}</span>
      </button>

      <div class="listas" id="listas-filtros" [class.abierto]="abierto()">
        @if (!accesos()) {
        <div class="campo">
          <label for="f-anio">Año</label>
          <select id="f-anio" [ngModel]="valores().anio" (ngModelChange)="elegir('anio', $event)">
            <option value="">Todos los años</option>
            @for (o of anios(); track o.valor) { <option [value]="o.valor">{{ o.texto }}</option> }
          </select>
        </div>
        }
        <div class="campo">
          <label for="f-mes">Mes</label>
          <select id="f-mes" [ngModel]="valores().mes" (ngModelChange)="elegir('mes', $event)">
            <option value="">Todos los meses</option>
            @for (o of meses(); track o.valor) { <option [value]="o.valor">{{ o.texto }}</option> }
          </select>
        </div>
        @if (mostrarSeccion()) {
          <div class="campo">
            <label for="f-seccion">Sección</label>
            <select id="f-seccion" [ngModel]="valores().seccion" (ngModelChange)="elegir('seccion', $event)">
              <option value="">Todas las secciones</option>
              @for (o of secciones(); track o.valor) { <option [value]="o.valor">{{ o.texto }}</option> }
            </select>
          </div>
        }
        @if (!accesos()) {
        <div class="campo">
          <label for="f-tipo">Tipo de documento</label>
          <select id="f-tipo" [ngModel]="valores().tipo" (ngModelChange)="elegir('tipo', $event)">
            <option value="">Todos los tipos</option>
            @for (o of tipos(); track o.valor) { <option [value]="o.valor">{{ o.texto }}</option> }
          </select>
        </div>
        }
      </div>

      <div class="pie">
        @if (total() !== null) {
          <p role="status">{{ total() }} {{ total() === 1 ? 'documento' : 'documentos' }}</p>
        }
        @if (errorOpciones()) { <span class="aviso">No se pudieron cargar las opciones de los filtros.</span> }
        <button type="button" class="btn btn-secundario" (click)="limpiar.emit()" [disabled]="activos() === 0 && !valores().q">Limpiar filtros</button>
      </div>
    </div>
  `,
})
export class FiltrosDocumentos {
  readonly valores = input.required<ValoresFiltrosDocumentos>();
  readonly opciones = input<FiltrosPublicos | null>(null);
  readonly mostrarSeccion = input(true);
  /** Año y Tipo como accesos directos (botones) en vez de listas. */
  readonly accesos = input(false);
  readonly total = input<number | null>(null);
  readonly errorOpciones = input(false);

  /** Emite todos los valores (con el texto escrito) cuando se busca o se elige una opción. */
  readonly cambiar = output<ValoresFiltrosDocumentos>();
  readonly limpiar = output<void>();

  protected readonly texto = signal('');
  protected readonly abierto = signal(false);

  protected readonly activos = computed(() => {
    const v = this.valores();
    return [v.anio, v.mes, this.mostrarSeccion() ? v.seccion : '', v.tipo].filter((x) => !!x).length;
  });

  /** Filtros que quedan dentro de las listas plegables (los accesos directos están siempre a la vista). */
  protected readonly activosListas = computed(() => {
    const v = this.valores();
    const propios = this.accesos() ? [] : [v.anio, v.tipo];
    return [v.mes, this.mostrarSeccion() ? v.seccion : '', ...propios].filter((x) => !!x).length;
  });

  protected readonly anios = computed(() => this.vista(this.opciones()?.anios.map((o) => ({ valor: String(o.valor), texto: `${o.valor} (${o.total})` })), this.valores().anio, (v) => v));
  protected readonly meses = computed(() => this.vista(this.opciones()?.meses.map((o) => ({ valor: String(o.valor), texto: `${capitalizar(nombreMes(o.valor))} (${o.total})` })), this.valores().mes, (v) => capitalizar(nombreMes(Number(v))) || v));
  protected readonly secciones = computed(() => this.vista(this.opciones()?.secciones.map((o) => ({ valor: o.slug, texto: `${o.nombre} (${o.total})` })), this.valores().seccion, (v) => v));
  protected readonly tipos = computed(() => this.vista(this.opciones()?.tipos.map((o) => ({ valor: o.valor, texto: `${etiquetaTipoDocumento(o.valor)} (${o.total})` })), this.valores().tipo, etiquetaTipoDocumento));

  constructor() {
    // El texto escrito sigue a la URL cuando esta cambia (por ejemplo, al limpiar).
    effect(() => this.texto.set(this.valores().q));
  }

  /** Agrega el valor elegido si la API ya no lo trae (sin documentos), para que se vea y se pueda quitar. */
  private vista(opciones: OpcionVista[] | undefined, actual: string, etiqueta: (v: string) => string): OpcionVista[] {
    const lista = opciones ?? [];
    if (actual && !lista.some((o) => o.valor === actual)) return [{ valor: actual, texto: `${etiqueta(actual)} (0)` }, ...lista];
    return lista;
  }

  protected buscar(ev: Event): void {
    ev.preventDefault();
    this.cambiar.emit({ ...this.valores(), q: this.texto().trim() });
  }

  protected elegir(campo: 'anio' | 'mes' | 'seccion' | 'tipo', valor: string): void {
    this.cambiar.emit({ ...this.valores(), q: this.texto().trim(), [campo]: valor ?? '' });
  }
}
