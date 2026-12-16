import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { mensajeDeError } from '../../core/http/mensaje-de-error';
import { FechaPyPipe } from '../../shared/pipes/fecha-py.pipe';
import { PagedResult } from '../../shared/models/paged-result';
import { PublicacionPublicaResumen } from '../../shared/models/publicacion-publica-resumen';
import { CabeceraPublica } from '../../shared/ui/cabecera-publica';
import { Paginador } from '../../shared/ui/paginador';
import { descripcionPeriodo } from '../../shared/util/periodo';
import { PublicoService } from './publico.service';

const TAMANO = 20;

const aNumero = (v: string | undefined): number | null => {
  if (v === undefined || v.trim() === '') return null;
  const n = Number(v);
  return Number.isInteger(n) && n > 0 ? n : null;
};

/**
 * Listado público de un módulo. /nominas lo usa con data { slug: 'nominas' }; /transparencia/:slug con el parámetro.
 * Los filtros viven en la URL (q, anio, periodo, pagina) y llegan como inputs por withComponentInputBinding.
 */
@Component({
  selector: 'app-listado-publico-page',
  imports: [ReactiveFormsModule, RouterLink, Paginador, CabeceraPublica, FechaPyPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-cabecera-publica />
    <main id="contenido" tabindex="-1" class="contenedor">
      <h1>{{ tituloMostrado() }}</h1>

      <form class="filtros" [formGroup]="form" (ngSubmit)="buscar()" role="search" aria-label="Buscar publicaciones">
        <div class="campo">
          <label for="f-q">Buscar por texto</label>
          <input id="f-q" type="search" formControlName="q" autocomplete="off" />
        </div>
        <div class="campo">
          <label for="f-anio">Año</label>
          <input id="f-anio" type="number" inputmode="numeric" min="1" formControlName="anio" />
        </div>
        <div class="campo">
          <label for="f-periodo">Número de período</label>
          <input id="f-periodo" type="number" inputmode="numeric" min="1" formControlName="periodo" aria-describedby="f-periodo-ayuda" />
          <p class="ayuda" id="f-periodo-ayuda">Por ejemplo, el mes (1 a 12) o el trimestre.</p>
        </div>
        <div class="acciones">
          <button type="submit" class="btn btn-primario">Buscar</button>
          <button type="button" class="btn btn-secundario" (click)="limpiar()">Limpiar</button>
        </div>
      </form>

      @if (cargando()) {
        <p role="status">Cargando...</p>
      } @else if (error()) {
        <p class="alerta alerta-error" role="alert">{{ error() }}</p>
        <button type="button" class="btn btn-secundario" (click)="cargar()">Reintentar</button>
      } @else if (datos(); as d) {
        @if (d.items.length === 0) {
          <p role="status">No hay publicaciones que coincidan con la búsqueda.</p>
        } @else {
          <p role="status">{{ d.total }} {{ d.total === 1 ? 'publicación' : 'publicaciones' }}</p>
          <ul class="lista-tarjetas">
            @for (p of d.items; track p.id) {
              <li class="tarjeta">
                <h2><a [routerLink]="['/publicaciones', p.slugId]">{{ p.titulo }}</a></h2>
                <p class="ayuda">{{ textoPeriodo(p) }} · Publicada el {{ p.publicadoEnUtc | fechaPy }}</p>
                @if (p.resumen) { <p>{{ p.resumen }}</p> }
                @if (p.dependencia) { <p class="ayuda">{{ p.dependencia }}</p> }
              </li>
            }
          </ul>
          <app-paginador [pagina]="d.pagina" [tamano]="d.tamano" [total]="d.total" (cambiar)="irAPagina($event)" />
        }
      }
    </main>
  `,
})
export class ListadoPublicoPage {
  private readonly servicio = inject(PublicoService);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder).nonNullable;

  readonly slug = input<string>('');
  readonly titulo = input<string>('Publicaciones');
  readonly q = input<string>();
  readonly anio = input<string>();
  readonly periodo_ = input<string>(undefined, { alias: 'periodo' });
  readonly pagina = input<string>();

  protected readonly datos = signal<PagedResult<PublicacionPublicaResumen> | null>(null);
  protected readonly cargando = signal(false);
  protected readonly error = signal<string | null>(null);
  private readonly nombreModulo = signal<string | null>(null);
  protected readonly tituloMostrado = computed(() => this.nombreModulo() ?? this.titulo());
  protected readonly paginaActual = computed(() => aNumero(this.pagina()) ?? 1);

  protected readonly form = this.fb.group({ q: '', anio: '', periodo: '' });

  constructor() {
    effect(() => {
      // En /transparencia/:slug el título sale del módulo; en /nominas viene de la ruta.
      const slug = this.slug();
      this.nombreModulo.set(null);
      if (slug && this.titulo() === 'Publicaciones') {
        this.servicio.modulo(slug).subscribe({ next: (m) => this.nombreModulo.set(m.nombre), error: () => undefined });
      }
    });
    effect(() => {
      // La URL manda: al cambiar cualquier filtro se vuelve a cargar y se refleja en el formulario.
      this.form.setValue({ q: this.q() ?? '', anio: this.anio() ?? '', periodo: this.periodo_() ?? '' }, { emitEvent: false });
      this.cargar();
    });
  }

  protected textoPeriodo(p: PublicacionPublicaResumen): string {
    return descripcionPeriodo(p.tipoPeriodo, p.anioPeriodo, p.numeroPeriodo);
  }

  protected cargar(): void {
    this.cargando.set(true);
    this.error.set(null);
    this.servicio
      .publicaciones({
        pagina: this.paginaActual(),
        tamano: TAMANO,
        moduloSlug: this.slug() || undefined,
        q: this.q(),
        anioPeriodo: aNumero(this.anio()),
        numeroPeriodo: aNumero(this.periodo_()),
      })
      .subscribe({
        next: (d) => { this.datos.set(d); this.cargando.set(false); },
        error: (e) => { this.error.set(mensajeDeError(e, 'No se pudo cargar el listado. Intente nuevamente.')); this.cargando.set(false); },
      });
  }

  protected buscar(): void {
    this.navegar(1);
  }

  protected limpiar(): void {
    this.form.reset({ q: '', anio: '', periodo: '' });
    this.navegar(1);
  }

  protected irAPagina(n: number): void {
    this.navegar(n);
  }

  private navegar(pagina: number): void {
    const v = this.form.getRawValue();
    const queryParams = {
      q: v.q.trim() || null,
      anio: aNumero(String(v.anio ?? '')) ,
      periodo: aNumero(String(v.periodo ?? '')),
      pagina: pagina > 1 ? pagina : null,
    };
    void this.router.navigate([], { queryParams, queryParamsHandling: 'merge' });
  }
}
