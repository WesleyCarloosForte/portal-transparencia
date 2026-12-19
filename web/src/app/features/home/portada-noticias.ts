import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { mensajeDeError } from '../../core/http/mensaje-de-error';
import { PublicacionPublicaResumen } from '../../shared/models/publicacion-publica-resumen';
import { TarjetaNoticia } from '../../shared/ui/tarjeta-noticia';
import { PublicoService } from '../publico/publico.service';

export const SECCION_NOTICIAS = 'noticias-y-actividades';

/** Las 4 noticias más recientes por fecha del documento: una grande y tres chicas. Si la carga falla, solo falla este bloque. */
@Component({
  selector: 'app-portada-noticias',
  imports: [RouterLink, TarjetaNoticia],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; }
    .cabecera { display: flex; flex-wrap: wrap; align-items: baseline; justify-content: space-between; gap: 0 var(--sp-4); margin-bottom: var(--sp-4); }
    h2 { margin: 0; }
    .todas { display: inline-flex; align-items: center; min-height: var(--alto-toque); font-weight: 600; }
    ul { list-style: none; margin: 0; padding: 0; }
    ul li { border-bottom: 1px solid var(--color-borde-suave); }
    ul li:last-child { border-bottom: 0; }
    .destacada { margin-bottom: var(--sp-4); }
    @media (min-width: 45rem) {
      ul { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: var(--sp-6); }
      ul li { border-bottom: 0; }
    }
  `,
  template: `
    <section aria-labelledby="t-noticias">
      <div class="cabecera">
        <h2 id="t-noticias">Noticias</h2>
        <a class="todas" routerLink="/noticias">Ver todas las noticias</a>
      </div>
      @if (cargando()) {
        <p role="status">Cargando noticias...</p>
      } @else if (error()) {
        <p class="alerta alerta-error" role="alert">{{ error() }}</p>
        <button type="button" class="btn btn-secundario" (click)="cargar()">Reintentar</button>
      } @else if (items().length === 0) {
        <p>Todavía no hay noticias publicadas.</p>
      } @else {
        @if (principal(); as p) {
          <div class="destacada"><app-tarjeta-noticia [pub]="p" [destacada]="true" /></div>
        }
        @if (resto().length > 0) {
          <ul>
            @for (n of resto(); track n.id) {
              <li><app-tarjeta-noticia [pub]="n" /></li>
            }
          </ul>
        }
      }
    </section>
  `,
})
export class PortadaNoticias implements OnInit {
  private readonly servicio = inject(PublicoService);

  protected readonly items = signal<PublicacionPublicaResumen[]>([]);
  protected readonly cargando = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly principal = computed(() => this.items()[0] ?? null);
  protected readonly resto = computed(() => this.items().slice(1));

  ngOnInit(): void {
    this.cargar();
  }

  protected cargar(): void {
    this.cargando.set(true);
    this.error.set(null);
    this.servicio.publicaciones({ pagina: 1, tamano: 4, moduloSlug: SECCION_NOTICIAS, orden: 'fecha' }).subscribe({
      next: (d) => { this.items.set(d.items); this.cargando.set(false); },
      error: (e) => { this.error.set(mensajeDeError(e, 'No se pudieron cargar las noticias.')); this.cargando.set(false); },
    });
  }
}
