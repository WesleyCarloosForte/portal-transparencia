import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormArray, FormBuilder, FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { mensajeDeError } from '../../../core/http/mensaje-de-error';
import { PagedResult } from '../../../shared/models/paged-result';
import { Paginador } from '../../../shared/ui/paginador';
import { ROLES_DISPONIBLES } from './roles-disponibles';
import { UsuarioListado } from './usuario-listado';
import { UsuariosService } from './usuarios.service';

const TAMANO = 20;

@Component({
  selector: 'app-usuarios-page',
  imports: [ReactiveFormsModule, Paginador],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Usuarios</h1>

    @if (mensaje()) { <p class="alerta alerta-ok" role="status">{{ mensaje() }}</p> }
    @if (error()) { <p class="alerta alerta-error" id="error-usuarios" role="alert" tabindex="-1">{{ error() }}</p> }

    <section aria-labelledby="titulo-listado">
      <h2 id="titulo-listado">Listado</h2>
      @if (cargando()) {
        <p role="status">Cargando...</p>
      } @else if (datos(); as d) {
        @if (d.items.length === 0) {
          <p>No hay usuarios registrados.</p>
        } @else {
          <div class="tabla-scroll" tabindex="0" role="region" aria-label="Tabla de usuarios">
            <table>
              <caption class="solo-lectores">Usuarios del sistema</caption>
              <thead><tr><th scope="col">Nombre</th><th scope="col">Correo</th><th scope="col">Roles</th><th scope="col">Estado</th></tr></thead>
              <tbody>
                @for (u of d.items; track u.id) {
                  <tr>
                    <td>{{ u.nombre }}</td>
                    <td>{{ u.email }}</td>
                    <td>{{ u.roles?.join(', ') || '-' }}</td>
                    <td>{{ u.activo === undefined ? '-' : u.activo ? 'Activo' : 'Inactivo' }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
          <app-paginador [pagina]="d.pagina" [tamano]="d.tamano" [total]="d.total" (cambiar)="cargar($event)" />
        }
      }
    </section>

    <section aria-labelledby="titulo-alta">
      <h2 id="titulo-alta">Nuevo usuario</h2>
      <form [formGroup]="form" (ngSubmit)="crear()" novalidate>
        <div class="campo">
          <label for="nombre">Nombre completo</label>
          <input id="nombre" type="text" formControlName="nombre" autocomplete="off" required
            [attr.aria-invalid]="invalido('nombre')" [attr.aria-describedby]="invalido('nombre') ? 'nombre-error' : null" />
          @if (invalido('nombre')) { <p class="error-campo" id="nombre-error">Ingrese el nombre.</p> }
        </div>
        <div class="campo">
          <label for="nuevo-email">Correo electrónico</label>
          <input id="nuevo-email" type="email" formControlName="email" autocomplete="off" required
            [attr.aria-invalid]="invalido('email')" [attr.aria-describedby]="invalido('email') ? 'nuevo-email-error' : null" />
          @if (invalido('email')) { <p class="error-campo" id="nuevo-email-error">Ingrese un correo electrónico válido.</p> }
        </div>
        <div class="campo">
          <label for="nuevo-password">Contraseña inicial</label>
          <input id="nuevo-password" type="password" formControlName="password" autocomplete="new-password" required
            aria-describedby="password-ayuda nuevo-password-error" [attr.aria-invalid]="invalido('password')" />
          <p class="ayuda" id="password-ayuda">Mínimo 12 caracteres.</p>
          @if (invalido('password')) { <p class="error-campo" id="nuevo-password-error">La contraseña debe tener al menos 12 caracteres.</p> }
        </div>
        <fieldset>
          <legend>Roles</legend>
          @for (r of roles; track r.valor; let i = $index) {
            <div class="check">
              <input type="checkbox" [id]="'rol-' + r.valor" [formControl]="rolesForm.controls[i]" />
              <label [for]="'rol-' + r.valor">{{ r.etiqueta }}</label>
            </div>
          }
        </fieldset>
        <button type="submit" class="btn btn-primario" [disabled]="guardando()">{{ guardando() ? 'Guardando...' : 'Crear usuario' }}</button>
      </form>
    </section>
  `,
})
export class UsuariosPage implements OnInit {
  private readonly servicio = inject(UsuariosService);
  private readonly fb = inject(FormBuilder).nonNullable;

  protected readonly roles = ROLES_DISPONIBLES;
  protected readonly datos = signal<PagedResult<UsuarioListado> | null>(null);
  protected readonly cargando = signal(false);
  protected readonly guardando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly mensaje = signal<string | null>(null);

  protected readonly rolesForm = new FormArray(ROLES_DISPONIBLES.map(() => new FormControl(false, { nonNullable: true })));
  protected readonly form = this.fb.group({
    nombre: ['', [Validators.required]],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(12)]],
    roles: this.rolesForm,
  });

  ngOnInit(): void {
    this.cargar(1);
  }

  protected invalido(campo: 'nombre' | 'email' | 'password'): boolean {
    const c = this.form.controls[campo];
    return c.invalid && (c.touched || c.dirty);
  }

  protected cargar(pagina: number): void {
    this.cargando.set(true);
    this.servicio.listar(pagina, TAMANO).subscribe({
      next: (d) => { this.datos.set(d); this.cargando.set(false); },
      error: (e) => { this.cargando.set(false); this.fallo(e); },
    });
  }

  protected crear(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      setTimeout(() => (document.querySelector('form input.ng-invalid') as HTMLElement | null)?.focus());
      return;
    }
    const v = this.form.getRawValue();
    const roles = ROLES_DISPONIBLES.filter((_, i) => v.roles[i]).map((r) => r.valor);
    this.guardando.set(true);
    this.error.set(null);
    this.mensaje.set(null);
    this.servicio.crear({ nombre: v.nombre, email: v.email, password: v.password, roles }).subscribe({
      next: () => {
        this.guardando.set(false);
        this.mensaje.set('Usuario creado.');
        this.form.reset();
        this.cargar(this.datos()?.pagina ?? 1);
      },
      error: (e) => { this.guardando.set(false); this.fallo(e); },
    });
  }

  private fallo(e: unknown): void {
    this.error.set(mensajeDeError(e));
    setTimeout(() => document.getElementById('error-usuarios')?.focus());
  }
}
