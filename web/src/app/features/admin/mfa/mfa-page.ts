import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { MfaConfiguracion } from '../../../core/auth/mfa-configuracion';
import { mensajeDeError } from '../../../core/http/mensaje-de-error';

@Component({
  selector: 'app-mfa-page',
  imports: [ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Configurar verificación en dos pasos</h1>
    @if (error()) { <p class="alerta alerta-error" id="error-mfa" role="alert" tabindex="-1">{{ error() }}</p> }
    @if (!config()) {
      <p>Su cuenta requiere un segundo factor (TOTP). Genere una clave y regístrela en su aplicación autenticadora.</p>
      <button type="button" class="btn btn-primario" (click)="generar()" [disabled]="cargando()">Generar clave</button>
    } @else {
      <ol>
        <li>En su aplicación autenticadora elija agregar una cuenta mediante clave manual o enlace.</li>
        <li>
          Clave compartida (trátela como un secreto):
          <code class="secreto">{{ config()!.claveCompartida }}</code>
        </li>
        <li>
          URI del autenticador:
          <code class="secreto">{{ config()!.uriAutenticador }}</code>
        </li>
        <li>Ingrese abajo el código de 6 dígitos que muestra la aplicación.</li>
      </ol>
      <form [formGroup]="form" (ngSubmit)="activar()" novalidate>
        <div class="campo">
          <label for="codigo">Código de verificación</label>
          <input id="codigo" type="text" inputmode="numeric" autocomplete="one-time-code" maxlength="6" formControlName="codigo" required
            [attr.aria-invalid]="form.controls.codigo.invalid && form.controls.codigo.touched"
            [attr.aria-describedby]="form.controls.codigo.invalid && form.controls.codigo.touched ? 'codigo-error' : null" />
          @if (form.controls.codigo.invalid && form.controls.codigo.touched) { <p class="error-campo" id="codigo-error">Ingrese el código de 6 dígitos.</p> }
        </div>
        <button type="submit" class="btn btn-primario" [disabled]="cargando()">Activar</button>
      </form>
    }
  `,
})
export class MfaPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  protected readonly config = signal<MfaConfiguracion | null>(null);
  protected readonly cargando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    codigo: ['', [Validators.required, Validators.pattern(/^\d{6}$/)]],
  });

  protected generar(): void {
    this.cargando.set(true);
    this.error.set(null);
    this.auth.configurarMfa().subscribe({
      next: (c) => { this.config.set(c); this.cargando.set(false); },
      error: (e) => this.fallo(e, 'No se pudo generar la clave.'),
    });
  }

  protected activar(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) return;
    this.cargando.set(true);
    this.error.set(null);
    this.auth.activarMfa(this.form.controls.codigo.value).subscribe({
      next: () => { this.cargando.set(false); void this.router.navigate(['/admin']); },
      error: (e) => this.fallo(e, 'El código no es válido.'),
    });
  }

  private fallo(e: unknown, porDefecto: string): void {
    this.cargando.set(false);
    this.error.set(mensajeDeError(e, porDefecto));
    setTimeout(() => document.getElementById('error-mfa')?.focus());
  }
}
