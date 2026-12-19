import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { mensajeDeError } from '../../core/http/mensaje-de-error';
import { FiltrosPublicos } from '../../shared/models/filtros-publicos';
import { PagedResult } from '../../shared/models/paged-result';
import { PublicacionPublicaResumen } from '../../shared/models/publicacion-publica-resumen';
import { Paginador } from '../../shared/ui/paginador';
import { TarjetaNoticia } from '../../shared/ui/tarjeta-noticia';
import { SECCION_NOTICIAS } from '../home/portada-noticias';
import { PublicoService } from '../publico/publico.service';

const TAMANO = 12;

const aNumero = (v: string | undefined): number | null => {
  if (v === undefined || v.trim() === '') return null;
  const n = Number(v);
  return Number.isInteger(n) && n > 0 ? n : null;
};

/** /noticias: por fecha del documento, con buscador, filtro por año y paginación. Los filtros viven en la URL (q, anio, pagina). */
@Component({
  selector: 'app-noticias-page',
  imports: [ReactiveFormsModule, Paginador, TarjetaNoticia],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .filtros-noticias { display: grid; grid-template-columns: minmax(0, 2fr) minmax(0, 1fr) auto; gap: 0 1rem; align-items: end; margin: 1rem 0 .5rem; padding: 1rem 1rem .25rem; background: var(--color-superficie); border-radius: var(--radio); }
    .fila-busqueda { display: flex; gap: .5rem; }
    .fila-busqueda input { flex: 1; min-width: 0; }
    .resultado { margin: 1rem 0; }
    .resultado p { margin: 0; font-weight: 600; }
    ul.noticias { list-style: none; margin: 0; padding: 0; display: grid; grid-template-columns: repeat(auto-fill, minmax(min(16rem, 100%), 1fr)); gap: 1.25rem; }
    @media (max-width: 48rem) { .filtros-noticias { grid-template-columns: minmax(0, 1fr); } }
    @media (max-width: 40rem) { .fila-busqueda { flex-direction: column; } }
  `,
  template: `
    <main id="contenido" tabindex="-1" class="contenedor">
      <h1>Noticias</h1>

      <form class="filtros-noticias" [formGroup]="form" (ngSubmit)="buscar()" role="search" aria-label="Buscar noticias">
        <div class="campo">
          <label for="n-q">Buscar noticias</label>
          <div class="fila-busqueda">
            <input id="n-q" type="search" formControlName="q" autocomplete="off" />
            <button type="submit" class="btn btn-primario">Buscar</button>
          </div>
        </div>
        <div class="campo">
          <label for="n-anio">Año</label>
          <select id="n-anio" formControlName="anio" (change)="buscar()" [attr.aria-describedby]="errorFiltros() ? 'n-anio-error' : null">
            <option value="">Todos los años</option>
            @for (a of anios(); track a.valor) {
              <option [value]="a.valor">{{ a.valor }} ({{ a.total }})</option>
            }
          </select>
          @if (errorFiltros()) { <p class="error-campo" id="n-anio-error">No se pudieron cargar los años.</p> }
        </div>
        <div class="campo">
          <button type="button" class="btn btn-secundario" (click)="limpiar()" [disabled]="!hayFiltros()">Limpiar filtros</button>
        </div>
      </form>

      @if (cargando()) {
        <p role="status">Cargando noticias...</p>
      } @else if (error()) {
        <p class="alerta alerta-error" role="alert">{{ error() }}</p>
        <button type="button" class="btn btn-secundario" (click)="cargar()">Reintentar</button>
      } @else if (datos(); as d) {
        @if (d.items.length === 0) {
          <p role="status">No hay noticias que coincidan con la búsqueda.</p>
        } @else {
          <div class="resultado"><p role="status">{{ d.total }} {{ d.total === 1 ? 'noticia' : 'noticias' }}</p></div>
          <ul class="noticias">
            @for (n of d.items; track n.id) {
              <li><app-tarjeta-noticia [pub]="n" /></li>
            }
          </ul>
          <app-paginador [pagina]="d.pagina" [tamano]="d.tamano" [total]="d.total" (cambiar)="irAPagina($event)" />
        }
      }
    </main>
  `,
})
export class NoticiasPage {
  private readonly servicio = inject(PublicoService);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder).nonNullable;

  readonly q = input<string>();
  readonly anio = input<string>();
  readonly pagina = input<string>();

  protected readonly datos = signal<PagedResult<PublicacionPublicaResumen> | null>(null);
  protected readonly cargando = signal(false);
  protected readonly error = signal<string | null>(null);
  private readonly filtros = signal<FiltrosPublicos | null>(null);
  protected readonly errorFiltros = signal(false);
  protected readonly anios = computed(() => this.filtros()?.anios ?? []);
  protected readonly paginaActual = computed(() => aNumero(this.pagina()) ?? 1);
  protected readonly hayFiltros = computed(() => !!(this.q()?.trim() || aNumero(this.anio())));

  protected readonly form = this.fb.group({ q: '', anio: '' });

  constructor() {
    effect(() => {
      // La URL manda: al cambiar un filtro se vuelve a cargar y se refleja en el formulario.
      this.form.setValue({ q: this.q() ?? '', anio: this.anio() ?? '' }, { emitEvent: false });
      this.cargar();
    });
    effect(() => {
      // Los años disponibles cambian con el texto buscado, pero nunca con el propio año.
      const q = this.q();
      this.errorFiltros.set(false);
      this.servicio.filtros({ q, moduloSlug: SECCION_NOTICIAS }).subscribe({
        next: (f) => this.filtros.set(f),
        error: () => { this.filtros.set(null); this.errorFiltros.set(true); },
      });
    });
  }

  protected cargar(): void {
    this.cargando.set(true);
    this.error.set(null);
    this.servicio
      .publicaciones({ pagina: this.paginaActual(), tamano: TAMANO, moduloSlug: SECCION_NOTICIAS, orden: 'fecha', q: this.q(), anioPeriodo: aNumero(this.anio()) })
      .subscribe({
        next: (d) => { this.datos.set(d); this.cargando.set(false); },
        error: (e) => { this.error.set(mensajeDeError(e, 'No se pudieron cargar las noticias. Intente nuevamente.')); this.cargando.set(false); },
      });
  }

  protected buscar(): void {
    this.navegar(1);
  }

  protected limpiar(): void {
    this.form.reset({ q: '', anio: '' });
    this.navegar(1);
  }

  protected irAPagina(n: number): void {
    this.navegar(n);
  }

  private navegar(pagina: number): void {
    const v = this.form.getRawValue();
    const queryParams = { q: v.q.trim() || null, anio: aNumero(v.anio), pagina: pagina > 1 ? pagina : null };
    void this.router.navigate([], { queryParams, queryParamsHandling: 'merge' });
  }
}
