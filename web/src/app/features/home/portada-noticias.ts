import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { mensajeDeError } from '../../core/http/mensaje-de-error';
import { PublicacionPublicaResumen } from '../../shared/models/publicacion-publica-resumen';
import { IconoSitio } from '../../shared/ui/icono-sitio';
import { TarjetaNoticia } from '../../shared/ui/tarjeta-noticia';
import { PublicoService } from '../publico/publico.service';

export const SECCION_NOTICIAS = 'noticias-y-actividades';

/** Las 3 noticias más recientes por fecha del documento. Si la carga falla, solo falla este bloque. */
@Component({
  selector: 'app-portada-noticias',
  imports: [RouterLink, TarjetaNoticia, IconoSitio],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; }
    .cabecera { display: flex; flex-wrap: wrap; align-items: baseline; justify-content: space-between; gap: .5rem 1rem; margin-bottom: 1rem; }
    h2 { margin: 0; }
    .todas { display: inline-flex; align-items: center; gap: .4rem; min-height: 2.75rem; font-weight: 600; }
    ul { list-style: none; margin: 0; padding: 0; display: grid; grid-template-columns: repeat(auto-fit, minmax(min(16rem, 100%), 1fr)); gap: 1.25rem; }
  `,
  template: `
    <section aria-labelledby="t-noticias">
      <div class="cabecera">
        <h2 id="t-noticias">Noticias</h2>
        <a class="todas" routerLink="/noticias">Ver todas las noticias <app-icono-sitio nombre="flecha" /></a>
      </div>
      @if (cargando()) {
        <p role="status">Cargando noticias...</p>
      } @else if (error()) {
        <p class="alerta alerta-error" role="alert">{{ error() }}</p>
        <button type="button" class="btn btn-secundario" (click)="cargar()">Reintentar</button>
      } @else if (items().length === 0) {
        <p>Todavía no hay noticias publicadas.</p>
      } @else {
        <ul>
          @for (n of items(); track n.id) {
            <li><app-tarjeta-noticia [pub]="n" /></li>
          }
        </ul>
      }
    </section>
  `,
})
export class PortadaNoticias implements OnInit {
  private readonly servicio = inject(PublicoService);

  protected readonly items = signal<PublicacionPublicaResumen[]>([]);
  protected readonly cargando = signal(true);
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.cargar();
  }

  protected cargar(): void {
    this.cargando.set(true);
    this.error.set(null);
    this.servicio.publicaciones({ pagina: 1, tamano: 3, moduloSlug: SECCION_NOTICIAS, orden: 'fecha' }).subscribe({
      next: (d) => { this.items.set(d.items); this.cargando.set(false); },
      error: (e) => { this.error.set(mensajeDeError(e, 'No se pudieron cargar las noticias.')); this.cargando.set(false); },
    });
  }
}
