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
    :host { display: block; margin-top: 0; border-top: 1px solid var(--color-borde-suave); color: var(--color-texto-suave); font-size: var(--fs-chico); }
    .interior { max-width: var(--ancho-publico); margin: 0 auto; padding: var(--sp-6) var(--margen-pagina); display: grid; gap: var(--sp-5) var(--sp-7); grid-template-columns: 1.4fr 1fr 1fr; }
    p { margin: 0; }
    .nombre { font-size: 1rem; font-weight: 600; color: var(--color-profundo); }
    .logos { display: flex; flex-wrap: wrap; align-items: center; gap: var(--sp-4); margin-bottom: var(--sp-3); }
    .logo-escudo { width: 3rem; height: 3rem; object-fit: contain; flex: none; }
    .logo-admin { height: 2.75rem; width: auto; max-width: 100%; object-fit: contain; flex: none; }
    .dato { margin-top: var(--sp-1); overflow-wrap: anywhere; }
    h2 { font-size: var(--fs-chico); font-weight: 600; margin: 0 0 var(--sp-1); color: var(--color-profundo); }
    ul { list-style: none; margin: 0; padding: 0; display: flex; flex-wrap: wrap; gap: 0 var(--sp-4); }
    a { display: inline-flex; align-items: center; gap: var(--sp-2); min-height: var(--alto-toque); color: var(--color-primario); text-underline-offset: 3px; }
    a:hover { color: var(--color-primario-hover); }
    .personal { border-top: 1px solid var(--color-borde-suave); }
    .personal .interior { display: block; padding-top: var(--sp-2); padding-bottom: var(--sp-2); }
    @media (max-width: 48rem) { .interior { grid-template-columns: 1fr; } }
  `,
  template: `
    <footer>
      <div class="interior">
        <div>
          <div class="logos">
            <img class="logo-escudo" src="/imagenes/escudo-puerto-adela-160-f284d626.webp" alt="Escudo de la Municipalidad de Puerto Adela" width="48" height="48" />
            <img class="logo-admin" src="/imagenes/logo-administracion-400-9762607e.webp" alt="Administración Municipal 2026–2031" width="120" height="44" />
          </div>
          <p class="nombre">Municipalidad de Puerto Adela</p>
          <p class="dato">Canindeyú, República del Paraguay</p>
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
