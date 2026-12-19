import { ChangeDetectionStrategy, Component, OnInit, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { mensajeDeError } from '../../../core/http/mensaje-de-error';
import { RedesSocialesAdminService } from './redes-sociales-admin.service';

@Component({
  selector: 'app-redes-sociales-form',
  imports: [ReactiveFormsModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section aria-labelledby="t-redes-admin" style="margin-top: var(--sp-7); border-top: 1px solid var(--color-borde-suave); padding-top: var(--sp-6);">
      <h2 id="t-redes-admin">Redes sociales</h2>
      <p class="ayuda">Configurá los enlaces oficiales de Facebook e Instagram y las publicaciones de Instagram (/p/ o /reel/, máximo 6, una por línea). No requiere API de Meta.</p>
      @if (mensaje()) { <p class="alerta alerta-ok" role="status">{{ mensaje() }}</p> }
      @if (error()) { <p class="alerta alerta-error" role="alert">{{ error() }}</p> }

      @if (cargando()) {
        <p role="status">Cargando...</p>
      } @else {
        <form [formGroup]="form" (ngSubmit)="guardar()" novalidate>
          <div class="campo">
            <label for="r-fb">URL de Facebook (https://)</label>
            <input id="r-fb" type="url" formControlName="facebookUrl" placeholder="https://www.facebook.com/..." [attr.disabled]="!puedeEscribir() ? '' : null" />
          </div>
          <div class="campo">
            <label for="r-ig">URL de Instagram (https://)</label>
            <input id="r-ig" type="url" formControlName="instagramUrl" placeholder="https://www.instagram.com/..." [attr.disabled]="!puedeEscribir() ? '' : null" />
          </div>
          <div class="campo">
            <label for="r-posts">Publicaciones de Instagram (/p/ o /reel/, una por línea, máx. 6)</label>
            <textarea id="r-posts" rows="4" formControlName="instagramPosts" placeholder="https://www.instagram.com/p/..." [attr.disabled]="!puedeEscribir() ? '' : null"></textarea>
          </div>
          <div class="campo">
            <label>
              <input type="checkbox" formControlName="visibleEnInicio" [attr.disabled]="!puedeEscribir() ? '' : null" />
              Mostrar bloque de redes sociales en el Inicio
            </label>
          </div>
          @if (puedeEscribir()) {
            <button type="submit" class="btn btn-primario" [disabled]="guardando()">{{ guardando() ? 'Guardando...' : 'Guardar redes sociales' }}</button>
          }
        </form>
      }
    </section>
  `,
})
export class RedesSocialesForm implements OnInit {
  private readonly servicio = inject(RedesSocialesAdminService);
  private readonly fb = inject(FormBuilder).nonNullable;

  readonly puedeEscribir = input<boolean>(false);

  protected readonly cargando = signal(false);
  protected readonly guardando = signal(false);
  protected readonly mensaje = signal<string | null>(null);
  protected readonly error = signal<string | null>(null);
  private version = 0;

  protected readonly form = this.fb.group({
    facebookUrl: '',
    instagramUrl: '',
    instagramPosts: '',
    visibleEnInicio: true,
  });

  ngOnInit(): void {
    this.cargando.set(true);
    this.servicio.obtener().subscribe({
      next: (r) => {
        this.version = r.version;
        this.form.setValue({
          facebookUrl: r.facebookUrl ?? '',
          instagramUrl: r.instagramUrl ?? '',
          instagramPosts: (r.instagramPostsUrls ?? []).join('\n'),
          visibleEnInicio: r.visibleEnInicio,
        });
        this.cargando.set(false);
      },
      error: (e) => {
        this.error.set(mensajeDeError(e, 'No se pudo cargar la configuración de redes sociales.'));
        this.cargando.set(false);
      },
    });
  }

  protected guardar(): void {
    if (!this.puedeEscribir() || this.guardando()) return;
    this.guardando.set(true);
    this.mensaje.set(null);
    this.error.set(null);
    const v = this.form.getRawValue();
    const posts = v.instagramPosts
      .split(/\r?\n/)
      .map((l) => l.trim())
      .filter((l) => l.length > 0);
    this.servicio
      .guardar({
        facebookUrl: v.facebookUrl.trim() || null,
        instagramUrl: v.instagramUrl.trim() || null,
        instagramPostsUrls: posts,
        visibleEnInicio: v.visibleEnInicio,
        versionEsperada: this.version,
      })
      .subscribe({
        next: (r) => {
          this.version = r.version;
          this.form.setValue({
            facebookUrl: r.facebookUrl ?? '',
            instagramUrl: r.instagramUrl ?? '',
            instagramPosts: (r.instagramPostsUrls ?? []).join('\n'),
            visibleEnInicio: r.visibleEnInicio,
          });
          this.mensaje.set('Redes sociales guardadas correctamente.');
          this.guardando.set(false);
        },
        error: (e) => {
          this.error.set(mensajeDeError(e, 'No se pudo guardar la configuración de redes sociales.'));
          this.guardando.set(false);
        },
      });
  }
}
