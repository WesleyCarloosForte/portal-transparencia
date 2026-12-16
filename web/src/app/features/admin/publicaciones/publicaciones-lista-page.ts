import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { PERMISOS } from '../../../core/auth/permisos';
import { mensajeDeError } from '../../../core/http/mensaje-de-error';
import { ESTADOS, etiquetaEstado } from '../../../shared/models/estado-publicacion';
import { Modulo } from '../../../shared/models/modulo';
import { PagedResult } from '../../../shared/models/paged-result';
import { PublicacionResumen } from '../../../shared/models/publicacion-resumen';
import { FechaPyPipe } from '../../../shared/pipes/fecha-py.pipe';
import { Paginador } from '../../../shared/ui/paginador';
import { descripcionPeriodo } from '../../../shared/util/periodo';
import { ModulosAdminService } from '../modulos/modulos-admin.service';
import { PublicacionesAdminService } from './publicaciones-admin.service';

const TAMANO = 20;

const aNumero = (v: string | number | null | undefined): number | null => {
  if (v === undefined || v === null || String(v).trim() === '') return null;
  const n = Number(v);
  return Number.isInteger(n) && n > 0 ? n : null;
};

/** Listado administrativo. Los filtros viven en la URL (estado, modulo, anio, q, pagina). */
@Component({
  selector: 'app-publicaciones-lista-page',
  imports: [ReactiveFormsModule, RouterLink, Paginador, FechaPyPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Publicaciones</h1>
    @if (puedeCrear()) { <p><a class="btn btn-primario" routerLink="/admin/publicaciones/nueva">Nueva publicación</a></p> }

    <form class="filtros" [formGroup]="form" (ngSubmit)="buscar()" role="search" aria-label="Filtrar publicaciones">
      <div class="campo">
        <label for="a-q">Buscar por título</label>
        <input id="a-q" type="search" formControlName="q" autocomplete="off" />
      </div>
      <div class="campo">
        <label for="a-estado">Estado</label>
        <select id="a-estado" formControlName="estado">
          <option value="">Todos</option>
          @for (e of estados; track e) { <option [value]="e">{{ etiqueta(e) }}</option> }
        </select>
      </div>
      <div class="campo">
        <label for="a-modulo">Módulo</label>
        <select id="a-modulo" formControlName="modulo">
          <option value="">Todos</option>
          @for (m of modulos(); track m.id) { <option [value]="m.id">{{ m.nombre }}</option> }
        </select>
      </div>
      <div class="campo">
        <label for="a-anio">Año del período</label>
        <input id="a-anio" type="number" inputmode="numeric" min="1" formControlName="anio" />
      </div>
      <div class="acciones">
        <button type="submit" class="btn btn-primario">Filtrar</button>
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
        <p role="status">No hay publicaciones con esos filtros.</p>
      } @else {
        <div class="tabla-scroll" tabindex="0" role="region" aria-label="Tabla de publicaciones">
          <table>
            <caption class="solo-lectores">Publicaciones</caption>
            <thead><tr><th scope="col">Título</th><th scope="col">Estado</th><th scope="col">Período</th><th scope="col">Versión</th><th scope="col">Actualizada</th></tr></thead>
            <tbody>
              @for (p of d.items; track p.id) {
                <tr>
                  <td><a [routerLink]="['/admin/publicaciones', p.id]">{{ p.titulo }}</a></td>
                  <td>{{ etiqueta(p.estado) }}</td>
                  <td>{{ periodo(p) }}</td>
                  <td>{{ p.versionActual }}{{ p.versionPublicada ? ' (publicada: ' + p.versionPublicada + ')' : '' }}</td>
                  <td>{{ p.actualizadoEnUtc | fechaPy }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
        <app-paginador [pagina]="d.pagina" [tamano]="d.tamano" [total]="d.total" (cambiar)="navegar($event)" />
      }
    }
  `,
})
export class PublicacionesListaPage {
  private readonly servicio = inject(PublicacionesAdminService);
  private readonly modulosServicio = inject(ModulosAdminService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder).nonNullable;

  readonly estado = input<string>();
  readonly modulo = input<string>();
  readonly anio = input<string>();
  readonly q = input<string>();
  readonly pagina = input<string>();

  protected readonly estados = ESTADOS;
  protected readonly etiqueta = etiquetaEstado;
  protected readonly datos = signal<PagedResult<PublicacionResumen> | null>(null);
  protected readonly modulos = signal<Modulo[]>([]);
  protected readonly cargando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly puedeCrear = computed(() => this.auth.tienePermiso(PERMISOS.publicacionesEscribir));
  protected readonly form = this.fb.group({ q: '', estado: '', modulo: '', anio: '' as string | number });

  constructor() {
    // El filtro por módulo es opcional: si el usuario no puede leer módulos, se omite en silencio.
    this.modulosServicio.listar(false).subscribe({ next: (m) => this.modulos.set(m), error: () => undefined });
    effect(() => {
      this.form.setValue({ q: this.q() ?? '', estado: this.estado() ?? '', modulo: this.modulo() ?? '', anio: this.anio() ?? '' }, { emitEvent: false });
      this.cargar();
    });
  }

  protected periodo(p: PublicacionResumen): string {
    return descripcionPeriodo(p.tipoPeriodo, p.anioPeriodo, p.numeroPeriodo);
  }

  protected cargar(): void {
    this.cargando.set(true);
    this.error.set(null);
    this.servicio
      .listar({ pagina: aNumero(this.pagina()) ?? 1, tamano: TAMANO, estado: this.estado(), moduloId: this.modulo(), anioPeriodo: aNumero(this.anio()), q: this.q() })
      .subscribe({
        next: (d) => { this.datos.set(d); this.cargando.set(false); },
        error: (e) => { this.error.set(mensajeDeError(e)); this.cargando.set(false); },
      });
  }

  protected buscar(): void {
    this.navegar(1);
  }

  protected limpiar(): void {
    this.form.reset({ q: '', estado: '', modulo: '', anio: '' });
    this.navegar(1);
  }

  protected navegar(pagina: number): void {
    const v = this.form.getRawValue();
    void this.router.navigate([], {
      queryParams: { q: v.q.trim() || null, estado: v.estado || null, modulo: v.modulo || null, anio: aNumero(v.anio), pagina: pagina > 1 ? pagina : null },
      queryParamsHandling: 'merge',
    });
  }
}
