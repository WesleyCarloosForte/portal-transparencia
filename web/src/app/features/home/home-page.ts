import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { mensajeDeError } from '../../core/http/mensaje-de-error';
import { ModuloPublico } from '../../shared/models/modulo-publico';
import { CabeceraPublica } from '../../shared/ui/cabecera-publica';
import { PublicoService } from '../publico/publico.service';

/** Portada neutral: sin logo, con buscador y acceso a Nóminas. Los módulos salen de la API. */
@Component({
  selector: 'app-home-page',
  imports: [RouterLink, ReactiveFormsModule, CabeceraPublica],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-cabecera-publica />
    <main id="contenido" tabindex="-1" class="contenedor">
      <h1>Portal de Transparencia</h1>
      <p>Aquí puede consultar y descargar la información pública de la institución.</p>

      <form class="busqueda-portada" [formGroup]="form" (ngSubmit)="buscar()" role="search" aria-label="Buscar en el portal">
        <label for="buscar-portada">Buscar en las nóminas</label>
        <div class="fila">
          <input id="buscar-portada" type="search" formControlName="q" autocomplete="off" />
          <button type="submit" class="btn btn-primario">Buscar</button>
        </div>
      </form>

      <p><a class="btn btn-primario" routerLink="/nominas">Ver Nóminas</a></p>

      <section aria-labelledby="t-modulos">
        <h2 id="t-modulos">Otras secciones</h2>
        @if (cargando()) {
          <p role="status">Cargando...</p>
        } @else if (error()) {
          <p class="alerta alerta-error" role="alert">{{ error() }}</p>
        } @else if (modulos().length === 0) {
          <p>Todavía no hay secciones publicadas.</p>
        } @else {
          <ul class="lista-tarjetas">
            @for (m of modulos(); track m.id) {
              <li class="tarjeta">
                <h3><a [routerLink]="['/transparencia', m.slug]">{{ m.nombre }}</a></h3>
                @if (m.descripcion) { <p>{{ m.descripcion }}</p> }
              </li>
            }
          </ul>
        }
      </section>
    </main>
    <footer class="pie-publico"><a routerLink="/admin/ingresar">Acceso del personal autorizado</a></footer>
  `,
})
export class HomePage implements OnInit {
  private readonly servicio = inject(PublicoService);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder).nonNullable;

  protected readonly form = this.fb.group({ q: '' });
  protected readonly modulos = signal<ModuloPublico[]>([]);
  protected readonly cargando = signal(true);
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.servicio.modulos().subscribe({
      next: (m) => {
        // /nominas ya tiene su acceso propio: no se repite en la lista.
        this.modulos.set(m.filter((x) => x.slug !== 'nominas'));
        this.cargando.set(false);
      },
      error: (e) => { this.error.set(mensajeDeError(e, 'No se pudieron cargar las secciones.')); this.cargando.set(false); },
    });
  }

  protected buscar(): void {
    const q = this.form.getRawValue().q.trim();
    void this.router.navigate(['/nominas'], { queryParams: q ? { q } : {} });
  }
}
