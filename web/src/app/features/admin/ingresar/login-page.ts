import { ChangeDetectionStrategy, Component, ElementRef, inject, signal, viewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { mensajeDeError } from '../../../core/http/mensaje-de-error';

@Component({
  selector: 'app-login-page',
  imports: [ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <main id="contenido" tabindex="-1" class="contenedor estrecho">
      <h1>Ingresar al panel de administración</h1>

      @if (error()) {
        <p class="alerta alerta-error" id="error-login" role="alert">{{ error() }}</p>
      }

      <form [formGroup]="form" (ngSubmit)="enviar()" novalidate>
        @if (!pasoMfa()) {
          <div class="campo">
            <label for="email">Correo electrónico</label>
            <input id="email" type="email" formControlName="email" autocomplete="username" required
              [attr.aria-invalid]="mostrarError('email')" [attr.aria-describedby]="mostrarError('email') ? 'email-error' : null" />
            @if (mostrarError('email')) { <p class="error-campo" id="email-error">Ingrese un correo electrónico válido.</p> }
          </div>
          <div class="campo">
            <label for="password">Contraseña</label>
            <input id="password" type="password" formControlName="password" autocomplete="current-password" required
              [attr.aria-invalid]="mostrarError('password')" [attr.aria-describedby]="mostrarError('password') ? 'password-error' : null" />
            @if (mostrarError('password')) { <p class="error-campo" id="password-error">Ingrese su contraseña.</p> }
          </div>
        } @else {
          <p>Ingrese el código de 6 dígitos de su aplicación autenticadora.</p>
          <div class="campo">
            <label for="codigoMfa">Código de verificación</label>
            <input #codigo id="codigoMfa" type="text" inputmode="numeric" autocomplete="one-time-code" maxlength="6" formControlName="codigoMfa" required
              [attr.aria-invalid]="mostrarError('codigoMfa')" [attr.aria-describedby]="mostrarError('codigoMfa') ? 'codigo-error' : null" />
            @if (mostrarError('codigoMfa')) { <p class="error-campo" id="codigo-error">Ingrese el código de 6 dígitos.</p> }
          </div>
        }
        <button type="submit" class="btn btn-primario" [disabled]="enviando()">
          {{ enviando() ? 'Verificando...' : pasoMfa() ? 'Verificar código' : 'Ingresar' }}
        </button>
      </form>
    </main>
  `,
})
export class LoginPage {
  private readonly fb = inject(FormBuilder).nonNullable;
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly codigoInput = viewChild<ElementRef<HTMLInputElement>>('codigo');

  protected readonly pasoMfa = signal(false);
  protected readonly enviando = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly form = this.fb.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]],
    codigoMfa: ['', [Validators.pattern(/^\d{6}$/)]],
  });

  protected mostrarError(campo: 'email' | 'password' | 'codigoMfa'): boolean {
    const c = this.form.controls[campo];
    return c.invalid && (c.touched || c.dirty);
  }

  protected enviar(): void {
    const { email, password, codigoMfa } = this.form.getRawValue();
    if (this.pasoMfa()) {
      this.form.controls.codigoMfa.setValidators([Validators.required, Validators.pattern(/^\d{6}$/)]);
      this.form.controls.codigoMfa.updateValueAndValidity();
    }
    this.form.markAllAsTouched();
    const ctl = this.pasoMfa() ? this.form.controls.codigoMfa : null;
    if (this.form.controls.email.invalid || this.form.controls.password.invalid || ctl?.invalid) {
      this.enfocarPrimerInvalido();
      return;
    }
    this.error.set(null);
    this.enviando.set(true);
    this.auth.login({ email, password, ...(this.pasoMfa() ? { codigoMfa } : {}) }).subscribe({
      next: (resp) => {
        this.enviando.set(false);
        if (resp.requiereMfa) {
          this.pasoMfa.set(true);
          this.form.controls.codigoMfa.reset('');
          setTimeout(() => this.codigoInput()?.nativeElement.focus());
          return;
        }
        if (resp.requiereConfigurarMfa) {
          void this.router.navigate(['/admin/mfa']);
          return;
        }
        const destino = this.route.snapshot.queryParamMap.get('returnUrl');
        // Solo rutas internas de admin, para evitar redirecciones abiertas.
        void this.router.navigateByUrl(destino && /^\/admin(\/|$)/.test(destino) ? destino : '/admin');
      },
      error: (err) => {
        this.enviando.set(false);
        this.error.set(mensajeDeError(err, 'No se pudo iniciar sesión.'));
        document.getElementById('error-login')?.focus();
      },
    });
  }

  private enfocarPrimerInvalido(): void {
    setTimeout(() => (document.querySelector('input.ng-invalid') as HTMLElement | null)?.focus());
  }
}
