import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { AuthService } from '../../../core/auth/auth.service';
import { PERMISOS } from '../../../core/auth/permisos';
import { mensajeDeError } from '../../../core/http/mensaje-de-error';
import { GuardarModulo } from '../../../shared/models/guardar-modulo';
import { Modulo } from '../../../shared/models/modulo';
import { ModulosAdminService } from './modulos-admin.service';

@Component({
  selector: 'app-modulos-page',
  imports: [ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Módulos</h1>
    @if (mensaje()) { <p class="alerta alerta-ok" role="status">{{ mensaje() }}</p> }
    @if (error()) {
      <div class="alerta alerta-error" id="error-modulos" role="alert" tabindex="-1">
        <p>{{ error() }}</p>
        @if (conflicto()) { <button type="button" class="btn btn-secundario" (click)="cargar()">Recargar la lista</button> }
      </div>
    }

    <section aria-labelledby="t-lista">
      <h2 id="t-lista">Listado</h2>
      <div class="check">
        <input id="ver-inactivos" type="checkbox" [checked]="inactivos()" (change)="alternarInactivos($event)" />
        <label for="ver-inactivos">Mostrar módulos archivados</label>
      </div>
      @if (cargando()) {
        <p role="status">Cargando...</p>
      } @else if (modulos().length === 0) {
        <p>No hay módulos para mostrar.</p>
      } @else {
        <div class="tabla-scroll" tabindex="0" role="region" aria-label="Tabla de módulos">
          <table>
            <caption class="solo-lectores">Módulos del portal</caption>
            <thead><tr><th scope="col">Nombre</th><th scope="col">Identificador</th><th scope="col">Superior</th><th scope="col">Orden</th><th scope="col">Estado</th><th scope="col">Acciones</th></tr></thead>
            <tbody>
              @for (m of modulos(); track m.id) {
                <tr>
                  <td>{{ m.nombre }}</td>
                  <td>{{ m.slug }}</td>
                  <td>{{ nombreSuperior(m) }}</td>
                  <td>{{ m.orden }}</td>
                  <td>{{ !m.activo ? 'Archivado' : m.visible ? 'Visible' : 'Oculto' }}</td>
                  <td>
                    @if (puedeEscribir() && m.activo) {
                      <div class="acciones acciones-compactas">
                        <button type="button" class="btn btn-secundario" (click)="editar(m)" [attr.aria-label]="'Editar ' + m.nombre">Editar</button>
                        <button type="button" class="btn btn-secundario" (click)="pedirArchivar(m)" [attr.aria-label]="'Archivar ' + m.nombre">Archivar</button>
                      </div>
                    }
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }
    </section>

    @if (porArchivar(); as m) {
      <section class="confirmacion" role="alertdialog" aria-labelledby="t-conf" aria-describedby="d-conf">
        <h2 id="t-conf">¿Archivar el módulo "{{ m.nombre }}"?</h2>
        <p id="d-conf">El módulo deja de mostrarse. No se borra ningún dato.</p>
        <div class="acciones acciones-compactas">
          <button type="button" class="btn btn-primario" (click)="archivar(m)" [disabled]="guardando()">Sí, archivar</button>
          <button type="button" class="btn btn-secundario" (click)="porArchivar.set(null)">Cancelar</button>
        </div>
      </section>
    }

    @if (puedeEscribir()) {
      <section aria-labelledby="t-form">
        <h2 id="t-form">{{ editando() ? 'Editar módulo' : 'Nuevo módulo' }}</h2>
        <form [formGroup]="form" (ngSubmit)="guardar()" novalidate>
          <div class="campo">
            <label for="m-nombre">Nombre</label>
            <input id="m-nombre" type="text" formControlName="nombre" required [attr.aria-invalid]="invalido('nombre')" [attr.aria-describedby]="invalido('nombre') ? 'm-nombre-error' : null" />
            @if (invalido('nombre')) { <p class="error-campo" id="m-nombre-error">Ingrese el nombre.</p> }
          </div>
          <div class="campo">
            <label for="m-slug">Identificador en la dirección web</label>
            <input id="m-slug" type="text" formControlName="slug" autocomplete="off" [attr.aria-describedby]="invalido('slug') ? 'm-slug-ayuda m-slug-error' : 'm-slug-ayuda'" [attr.aria-invalid]="invalido('slug')" />
            <p class="ayuda" id="m-slug-ayuda">Solo minúsculas, números y guiones. Si lo deja vacío se genera desde el nombre.</p>
            @if (invalido('slug')) { <p class="error-campo" id="m-slug-error">Use solo minúsculas, números y guiones.</p> }
          </div>
          <div class="campo">
            <label for="m-desc">Descripción (opcional)</label>
            <input id="m-desc" type="text" formControlName="descripcion" />
          </div>
          <div class="campo">
            <label for="m-padre">Módulo superior (opcional)</label>
            <select id="m-padre" formControlName="parentId">
              <option value="">Ninguno</option>
              @for (o of opcionesPadre(); track o.id) { <option [value]="o.id">{{ o.nombre }}</option> }
            </select>
          </div>
          <div class="campo">
            <label for="m-orden">Orden</label>
            <input id="m-orden" type="number" inputmode="numeric" formControlName="orden" />
          </div>
          <div class="check">
            <input id="m-visible" type="checkbox" formControlName="visible" />
            <label for="m-visible">Visible en el portal</label>
          </div>
          <div class="acciones acciones-compactas">
            <button type="submit" class="btn btn-primario" [disabled]="guardando()">{{ guardando() ? 'Guardando...' : editando() ? 'Guardar cambios' : 'Crear módulo' }}</button>
            @if (editando()) { <button type="button" class="btn btn-secundario" (click)="cancelarEdicion()">Cancelar edición</button> }
          </div>
        </form>
      </section>
    }
  `,
})
export class ModulosPage implements OnInit {
  private readonly servicio = inject(ModulosAdminService);
  private readonly auth = inject(AuthService);
  private readonly fb = inject(FormBuilder).nonNullable;

  protected readonly modulos = signal<Modulo[]>([]);
  protected readonly inactivos = signal(false);
  protected readonly cargando = signal(false);
  protected readonly guardando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly conflicto = signal(false);
  protected readonly mensaje = signal<string | null>(null);
  protected readonly editando = signal<Modulo | null>(null);
  protected readonly porArchivar = signal<Modulo | null>(null);

  protected readonly puedeEscribir = computed(() => this.auth.tienePermiso(PERMISOS.modulosEscribir));
  protected readonly opcionesPadre = computed(() => this.modulos().filter((m) => m.activo && m.id !== this.editando()?.id));

  protected readonly form = this.fb.group({
    nombre: ['', [Validators.required]],
    slug: ['', [Validators.pattern(/^[a-z0-9]+(-[a-z0-9]+)*$/)]],
    descripcion: '',
    parentId: '',
    orden: 0,
    visible: true,
  });

  ngOnInit(): void {
    this.cargar();
  }

  protected invalido(c: 'nombre' | 'slug'): boolean {
    const x = this.form.controls[c];
    return x.invalid && (x.touched || x.dirty);
  }

  protected nombreSuperior(m: Modulo): string {
    return m.parentId ? (this.modulos().find((x) => x.id === m.parentId)?.nombre ?? '-') : '-';
  }

  protected alternarInactivos(ev: Event): void {
    this.inactivos.set((ev.target as HTMLInputElement).checked);
    this.cargar();
  }

  protected cargar(): void {
    this.cargando.set(true);
    this.limpiarAvisos();
    this.servicio.listar(this.inactivos()).subscribe({
      next: (m) => {
        this.modulos.set([...m].sort((a, b) => a.orden - b.orden || a.nombre.localeCompare(b.nombre, 'es')));
        // Si estaba editando, refresca tokenConcurrencia manteniendo los cambios escritos en el formulario.
        this.editando.update((ed) => (ed ? (m.find((x) => x.id === ed.id) ?? ed) : null));
        this.cargando.set(false);
      },
      error: (e) => { this.cargando.set(false); this.fallo(e); },
    });
  }

  protected editar(m: Modulo): void {
    this.editando.set(m);
    this.form.reset({ nombre: m.nombre, slug: m.slug, descripcion: m.descripcion ?? '', parentId: m.parentId ?? '', orden: m.orden, visible: m.visible });
    this.limpiarAvisos();
    document.getElementById('m-nombre')?.focus();
  }

  protected cancelarEdicion(): void {
    this.editando.set(null);
    this.form.reset({ nombre: '', slug: '', descripcion: '', parentId: '', orden: 0, visible: true });
  }

  protected guardar(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      setTimeout(() => (document.querySelector('form input.ng-invalid') as HTMLElement | null)?.focus());
      return;
    }
    const v = this.form.getRawValue();
    const actual = this.editando();
    const body: GuardarModulo = {
      parentId: v.parentId || null,
      slug: v.slug.trim() || null,
      nombre: v.nombre.trim(),
      descripcion: v.descripcion.trim() || null,
      orden: Number(v.orden) || 0,
      visible: v.visible,
    };
    if (actual) body.versionEsperada = actual.tokenConcurrencia;
    this.guardando.set(true);
    this.limpiarAvisos();
    const llamada = actual ? this.servicio.actualizar(actual.id, body) : this.servicio.crear(body);
    llamada.subscribe({
      next: () => {
        this.guardando.set(false);
        this.cancelarEdicion();
        this.cargar();
        this.mensaje.set(actual ? 'Módulo actualizado.' : 'Módulo creado.');
      },
      // El formulario no se toca: lo escrito se conserva ante 409, 403 o 400.
      error: (e) => { this.guardando.set(false); this.fallo(e); },
    });
  }

  protected pedirArchivar(m: Modulo): void {
    this.porArchivar.set(m);
  }

  protected archivar(m: Modulo): void {
    this.guardando.set(true);
    this.limpiarAvisos();
    this.servicio.archivar(m.id, m.tokenConcurrencia).subscribe({
      next: () => {
        this.guardando.set(false);
        this.porArchivar.set(null);
        this.cargar();
        this.mensaje.set('Módulo archivado.');
      },
      error: (e) => { this.guardando.set(false); this.porArchivar.set(null); this.fallo(e); },
    });
  }

  private limpiarAvisos(): void {
    this.error.set(null);
    this.conflicto.set(false);
    this.mensaje.set(null);
  }

  private fallo(e: unknown): void {
    this.error.set(mensajeDeError(e));
    this.conflicto.set((e as { status?: number })?.status === 409);
    setTimeout(() => document.getElementById('error-modulos')?.focus());
  }
}
