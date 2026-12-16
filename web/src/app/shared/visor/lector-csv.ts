import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, OnDestroy, OnInit, TemplateRef, computed, input, signal, viewChild } from '@angular/core';
import { Subscription } from 'rxjs';
import { codigoDeError, mensajeDeError } from '../../core/http/mensaje-de-error';
import { PaginaCsvPublica } from '../models/pagina-csv-publica';
import { BotonIcono } from '../ui/boton-icono';
import { registrarControles } from './ranura-controles-visor';
import { ContextoVisor } from './contexto-visor';

export const TAMANOS_PAGINA_CSV = [25, 50, 100, 200] as const;

/** Tabla del CSV con paginación de servidor. Las celdas se interpolan como texto (nunca como HTML). */
@Component({
  selector: 'app-lector-csv',
  imports: [BotonIcono],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: flex; flex-direction: column; height: 100%; min-height: 0; }
    .tabla { flex: 1; min-height: 0; overflow: auto; }
    .tabla[aria-busy='true'] { opacity: .6; }
    table { min-width: 100%; width: max-content; }
    th { position: sticky; top: 0; z-index: 1; white-space: nowrap; box-shadow: 0 1px 0 var(--color-borde-suave); }
    td { max-width: 28rem; min-width: 0; overflow-wrap: anywhere; word-break: break-word; }
    .ind { padding: 0 .25rem; font-size: .9rem; white-space: nowrap; font-variant-numeric: tabular-nums; }
    .filas-pp { width: auto; min-height: 0; height: 1.75rem; padding: 0 .25rem; border-width: 1px; font-size: .85rem; }
    @media (max-width: 40rem) {
      .solo-ancho { display: none; }
      .tabla { padding: .5rem .5rem 4rem; }
      table { width: 100%; }
      thead { position: absolute; width: 1px; height: 1px; overflow: hidden; clip-path: inset(50%); }
      table, tbody, tr, td { display: block; }
      tr { border: 1px solid var(--color-borde-suave); border-radius: var(--radio); padding: .25rem .5rem; margin-bottom: .75rem; }
      td { display: grid; grid-template-columns: minmax(5rem, 35%) minmax(0, 1fr); gap: .5rem; border: 0; padding: .3rem .25rem; max-width: none; }
      td::before { content: attr(data-etiqueta); font-weight: 600; color: var(--color-texto-suave); overflow-wrap: anywhere; }
    }
  `,
  template: `
    <ng-template #controles>
      @if (datos(); as d) {
        @if (d.totalFilas > 0) {
          <span class="ind solo-ancho" aria-live="polite">{{ numero(desde()) }}–{{ numero(hasta()) }} de {{ numero(d.totalFilas) }}</span>
          <select class="filas-pp solo-ancho" aria-label="Filas por página" title="Filas por página" (change)="cambiarTamano($event)">
            @for (t of tamanos; track t) { <option [value]="t" [selected]="t === tamano()">{{ t }}</option> }
          </select>
          <app-boton-icono icono="anterior" etiqueta="Página anterior" titulo="Anterior" [deshabilitado]="d.pagina <= 1" (pulsado)="ir(d.pagina - 1)" />
          <span class="ind" aria-live="polite">{{ d.pagina }} / {{ d.totalPaginas }}</span>
          <app-boton-icono icono="siguiente" etiqueta="Página siguiente" titulo="Siguiente" [deshabilitado]="d.pagina >= d.totalPaginas" (pulsado)="ir(d.pagina + 1)" />
        }
      }
    </ng-template>
    @if (estado() === 'cargando' && !datos()) {
      <p class="visor-estado" role="status">Cargando datos...</p>
    } @else if (estado() === 'error') {
      <div class="visor-estado" role="alert">
        <p class="alerta alerta-error">{{ error() }}</p>
        @if (reintentable()) {
          <button type="button" class="btn btn-secundario" (click)="reintentar()">Reintentar</button>
        }
      </div>
    } @else if (datos(); as d) {
      @if (d.totalFilas === 0) {
        <p class="visor-estado" role="status">Este archivo CSV no tiene filas para mostrar.</p>
      } @else {
        <div class="tabla" tabindex="0" role="region" aria-label="Contenido del archivo CSV" [attr.aria-busy]="estado() === 'cargando'">
          <table>
            <caption class="solo-lectores">Filas {{ desde() }} a {{ hasta() }} de {{ d.totalFilas }}. Codificación {{ d.codificacion }}.</caption>
            <thead><tr>@for (h of d.encabezados; track $index) { <th scope="col">{{ etiqueta(d, $index) }}</th> }</tr></thead>
            <tbody>
              @for (fila of d.filas; track $index) {
                <tr>@for (celda of fila; track $index) { <td [attr.data-etiqueta]="etiqueta(d, $index)">{{ celda }}</td> }</tr>
              }
            </tbody>
          </table>
        </div>
      }
    }
  `,
})
export class LectorCsv implements OnInit, OnDestroy {
  readonly contexto = input.required<ContextoVisor>();
  private readonly controles = viewChild<TemplateRef<unknown>>('controles');

  constructor() { registrarControles(() => this.controles()); }

  protected readonly tamanos = TAMANOS_PAGINA_CSV;
  protected readonly datos = signal<PaginaCsvPublica | null>(null);
  protected readonly estado = signal<'cargando' | 'ok' | 'error'>('cargando');
  protected readonly error = signal('');
  protected readonly reintentable = signal(true);
  protected readonly tamano = signal<number>(50);
  protected readonly desde = computed(() => { const d = this.datos(); return d ? (d.pagina - 1) * d.tamano + 1 : 0; });
  protected readonly hasta = computed(() => { const d = this.datos(); return d ? (d.pagina - 1) * d.tamano + d.filas.length : 0; });

  private pedida = 1;
  private peticion?: Subscription;

  ngOnInit(): void { this.cargar(1); }

  ngOnDestroy(): void { this.peticion?.unsubscribe(); }

  protected ir(pagina: number): void { this.cargar(pagina); }
  protected reintentar(): void { this.cargar(this.pedida); }

  protected cambiarTamano(ev: Event): void {
    this.tamano.set(Number((ev.target as HTMLSelectElement).value));
    this.cargar(1);
  }

  protected etiqueta(d: PaginaCsvPublica, i: number): string {
    return d.encabezados[i]?.trim() ? d.encabezados[i] : `Columna ${i + 1}`;
  }

  protected numero(n: number): string { return n.toLocaleString('es-PY'); }

  private cargar(pagina: number): void {
    const origen = this.contexto().cargarPaginaCsv;
    if (!origen) { this.fallar('Este archivo no se puede mostrar como tabla.'); return; }
    this.peticion?.unsubscribe();
    this.pedida = Math.max(1, pagina);
    this.estado.set('cargando');
    this.peticion = origen(this.pedida, this.tamano()).subscribe({
      next: (d) => { this.datos.set(d); this.estado.set('ok'); },
      error: (e) => this.fallar(this.mensaje(e), this.puedeReintentar(e)),
    });
  }

  private fallar(m: string, reintentable = true): void { this.error.set(m); this.reintentable.set(reintentable); this.estado.set('error'); }

  private puedeReintentar(e: unknown): boolean {
    if (!(e instanceof HttpErrorResponse)) return true;
    return e.status !== 413 && e.status !== 422 && codigoDeError(e) !== 'csv_demasiado_grande';
  }

  private mensaje(e: unknown): string {
    if (e instanceof HttpErrorResponse) {
      if (e.status === 413 || codigoDeError(e) === 'csv_demasiado_grande') return 'Este archivo es demasiado grande para verse en tabla. Descárguelo para abrirlo en su equipo.';
      if (e.status === 429 || e.status === 503) return 'Hay muchas consultas en este momento, inténtalo en unos segundos.';
      if (e.status === 400) return 'Este archivo no se puede mostrar como tabla CSV. Puede descargarlo.';
      if (e.status === 404) return 'El archivo ya no está disponible.';
      if (e.status === 422) return 'No se pudo mostrar este archivo como tabla: no se puede leer o tiene demasiadas columnas. Descárguelo para abrirlo en su equipo.';
    }
    return mensajeDeError(e, 'No se pudieron cargar las filas. Intente nuevamente.');
  }
}
