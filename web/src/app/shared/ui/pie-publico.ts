import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ContenidosPublicosService } from '../../features/institucional/contenidos-publicos.service';
import { correoValido } from '../util/datos-contacto';
import { IconoSitio } from './icono-sitio';
import { MENU_PUBLICO } from './menu-publico';

/** Pie del sitio público. Dirección y correo solo si están cargados; si la carga falla, el pie queda igual que antes. */
@Component({
  selector: 'app-pie-publico',
  imports: [RouterLink, IconoSitio],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; background: var(--color-profundo); color: #fff; }
    .interior { max-width: var(--ancho-publico); margin: 0 auto; padding: 2rem var(--espacio); display: grid; gap: 1.5rem 3rem; grid-template-columns: 1.2fr 1fr 1fr; }
    p { margin: 0; }
    .nombre { font-size: 1.25rem; font-weight: 700; }
    .lugar { color: var(--color-arena); margin-top: .25rem; }
    h2 { font-size: 1rem; margin: 0 0 .5rem; color: var(--color-arena); }
    ul { list-style: none; margin: 0; padding: 0; display: grid; gap: .1rem; }
    a { display: inline-flex; align-items: center; gap: .4rem; min-height: 2.5rem; color: #fff; text-underline-offset: 3px; }
    a:hover { color: var(--color-arena); }
    a:focus-visible { outline-color: var(--color-arena); }
    .dato { margin-top: .25rem; overflow-wrap: anywhere; }
    .personal { border-top: 1px solid rgba(225, 214, 168, .35); }
    .personal .interior { padding-top: 1rem; padding-bottom: 1rem; display: block; }
    @media (max-width: 48rem) { .interior { grid-template-columns: 1fr; } }
  `,
  template: `
    <footer>
      <div class="interior">
        <div>
          <p class="nombre">Municipalidad de Puerto Adela</p>
          <p class="lugar">Canindeyú, República del Paraguay</p>
          @if (direccion(); as d) { <p class="dato">{{ d }}</p> }
          @if (correo(); as c) { <p class="dato"><a [href]="'mailto:' + c">{{ c }}</a></p> }
        </div>
        <nav aria-label="Secciones del sitio">
          <h2>Secciones</h2>
          <ul>
            @for (item of items; track item.ruta) { <li><a [routerLink]="item.ruta">{{ item.texto }}</a></li> }
          </ul>
        </nav>
        <nav aria-label="Enlaces de interés">
          <h2>Información pública</h2>
          <ul>
            <li>
              <a href="https://informacionpublica.paraguay.gov.py/" target="_blank" rel="noopener noreferrer">
                Portal nacional de información pública <app-icono-sitio nombre="externo" /><span class="solo-lectores">(se abre en otra pestaña)</span>
              </a>
            </li>
          </ul>
        </nav>
      </div>
      <div class="personal">
        <div class="interior"><a routerLink="/admin/ingresar">Acceso del personal autorizado</a></div>
      </div>
    </footer>
  `,
})
export class PiePublico implements OnInit {
  private readonly servicio = inject(ContenidosPublicosService);
  private readonly datos = signal<Map<string, string>>(new Map());

  protected readonly items = MENU_PUBLICO;
  protected readonly direccion = computed(() => this.datos().get('contacto-direccion') || null);
  protected readonly correo = computed(() => correoValido(this.datos().get('contacto-correo')));

  ngOnInit(): void {
    this.servicio.listar('contacto').subscribe({
      next: (d) => this.datos.set(new Map(d.map((c) => [c.clave, c.texto.trim()]))),
      error: () => undefined,
    });
  }
}
