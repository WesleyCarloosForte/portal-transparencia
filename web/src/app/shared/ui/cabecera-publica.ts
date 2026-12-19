import { ChangeDetectionStrategy, Component, ElementRef, computed, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { NavigationEnd, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { filter } from 'rxjs';
import { ModulosPublicos } from '../../features/publico/modulos-publicos';
import { columnasTransparencia } from '../util/columnas-transparencia';
import { rutaSeccion } from '../util/ruta-seccion';
import { IconoSitio } from './icono-sitio';
import { MENU_PUBLICO } from './menu-publico';

const RUTA_TRANSPARENCIA = '/transparencia';

/**
 * Cabecera del sitio público: franja fina con el lugar, barra fija con el nombre en texto (sin escudo; el lugar queda
 * libre en `.marca` para sumarlo después), menú con página activa y buscador desplegable hacia /transparencia?q=.
 * Transparencia suma un submenú de divulgación (botón con aria-expanded, sin depender de hover) armado con los módulos de la API.
 */
@Component({
  selector: 'app-cabecera-publica',
  imports: [RouterLink, RouterLinkActive, FormsModule, IconoSitio],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '(document:click)': 'alHacerClic($event)' },
  styles: `
    :host { display: block; position: sticky; top: 0; z-index: 20; }
    .franja { margin: 0; background: var(--color-profundo); color: var(--color-arena); font-size: .875rem; line-height: 1.4; padding: .3rem var(--espacio); }
    .franja span { display: block; max-width: var(--ancho-publico); margin: 0 auto; }
    .barra { background: #fff; border-bottom: 1px solid var(--color-borde-suave); box-shadow: 0 1px 0 rgba(20, 61, 47, .04); }
    .interior { max-width: var(--ancho-publico); margin: 0 auto; padding: .5rem var(--espacio); display: flex; align-items: center; gap: .5rem 1.5rem; position: relative; }
    .marca { margin: 0; line-height: 1.15; }
    .marca a { display: block; color: var(--color-profundo); text-decoration: none; }
    .marca small { display: block; font-size: .875rem; font-weight: 500; color: var(--color-texto-suave); }
    .marca strong { display: block; font-size: 1.35rem; font-weight: 700; letter-spacing: -.01em; }
    nav { margin-left: auto; }
    nav ul { list-style: none; display: flex; gap: .25rem; margin: 0; padding: 0; }
    nav a { display: inline-flex; align-items: center; min-height: 2.75rem; padding: 0 .75rem; color: var(--color-texto); text-decoration: none; font-weight: 500; border-bottom: 3px solid transparent; }
    nav a:hover { color: var(--color-primario-hover); border-bottom-color: var(--color-borde-suave); }
    nav a.activo { color: var(--color-primario); font-weight: 700; border-bottom-color: var(--color-primario); }
    .boton { display: inline-flex; align-items: center; justify-content: center; gap: .4rem; min-width: 2.75rem; min-height: 2.75rem; padding: 0 .6rem; font: inherit; font-weight: 600; color: var(--color-primario);
      background: transparent; border: 2px solid transparent; border-radius: var(--radio); cursor: pointer; }
    .boton:hover, .boton[aria-expanded='true'] { background: var(--color-superficie); border-color: var(--color-borde-suave); }
    .boton-menu { display: none; }
    .item-sub { display: flex; align-items: center; }
    nav .boton-sub { min-width: 2.25rem; min-height: 2.75rem; padding: 0 .35rem; border-radius: var(--radio); }
    .boton-sub app-icono-sitio { transition: none; }
    .boton-sub[aria-expanded='true'] app-icono-sitio { transform: rotate(180deg); }
    @media (prefers-reduced-motion: no-preference) { .boton-sub app-icono-sitio { transition: transform .15s ease; } }
    .submenu { position: absolute; left: 0; right: 0; top: 100%; z-index: 30; display: grid; grid-template-columns: repeat(auto-fit, minmax(min(15rem, 100%), 1fr)); gap: 1.25rem 2rem;
      padding: 1.25rem var(--espacio) 1.5rem; background: #fff; border: 1px solid var(--color-borde-suave); border-top: 3px solid var(--color-primario); box-shadow: 0 10px 20px rgba(20, 61, 47, .14);
      max-height: calc(100vh - 8rem); overflow-y: auto; }
    .submenu[hidden] { display: none; }
    .submenu ul { display: block; }
    nav .submenu a { min-height: 2.5rem; width: 100%; padding: .35rem .5rem; border-bottom: 0; border-left: 3px solid transparent; font-weight: 500; overflow-wrap: anywhere; }
    nav .submenu a:hover { background: var(--color-superficie); border-left-color: var(--color-primario); }
    nav .submenu a.activo { background: var(--color-superficie); border-left-color: var(--color-primario); }
    .grupo-sin-enlace { display: block; padding: .35rem .5rem; margin-bottom: .25rem; font-weight: 700; color: var(--color-profundo); border-bottom: 1px solid var(--color-borde-suave); }
    nav .submenu a.grupo { font-weight: 700; color: var(--color-profundo); border-bottom: 1px solid var(--color-borde-suave); margin-bottom: .25rem; }
    .buscador { background: var(--color-superficie); border-bottom: 1px solid var(--color-borde-suave); }
    .buscador form { max-width: var(--ancho-publico); margin: 0 auto; padding: .75rem var(--espacio); display: flex; gap: .5rem; align-items: end; }
    .buscador .campo { flex: 1; margin: 0; min-width: 0; }
    @media (max-width: 56rem) {
      .boton-menu { display: inline-flex; margin-left: auto; }
      nav { display: none; position: absolute; left: 0; right: 0; top: 100%; margin: 0; background: #fff; border-bottom: 1px solid var(--color-borde-suave); box-shadow: 0 8px 16px rgba(20, 61, 47, .12); padding: .5rem var(--espacio) 1rem; max-height: calc(100vh - 6rem); overflow-y: auto; }
      .item-sub { flex-wrap: wrap; }
      .item-sub > a { flex: 1; min-width: 0; }
      nav .boton-sub { min-width: 2.75rem; border-bottom: 1px solid var(--color-borde-suave); border-radius: 0; }
      .submenu { position: static; flex-basis: 100%; display: block; padding: .25rem 0 .75rem .75rem; border: 0; border-left: 3px solid var(--color-borde-suave); box-shadow: none; max-height: none; overflow: visible; }
      .submenu .col + .col { margin-top: .75rem; }
      nav.abierto { display: block; }
      nav ul { flex-direction: column; gap: 0; }
      nav a { width: 100%; border-bottom: 1px solid var(--color-borde-suave); border-left: 3px solid transparent; }
      nav a.activo { border-left-color: var(--color-primario); border-bottom-color: var(--color-borde-suave); background: var(--color-superficie); }
      .buscador form { flex-direction: column; align-items: stretch; }
    }
  `,
  template: `
    <header (keydown.escape)="cerrarTodo()">
      <p class="franja"><span>Canindeyú, Paraguay</span></p>
      <div class="barra">
        <div class="interior">
          <p class="marca">
            <a routerLink="/" aria-label="Municipalidad de Puerto Adela, inicio">
              <small>Municipalidad de</small>
              <strong>Puerto Adela</strong>
            </a>
          </p>
          <nav id="menu-principal" aria-label="Principal" [class.abierto]="menuAbierto()">
            <ul>
              @for (item of items; track item.ruta) {
                <li [class.item-sub]="tieneSubmenu(item.ruta)" (focusout)="alSalirElFoco($event)">
                  <a [routerLink]="item.ruta" routerLinkActive="activo" ariaCurrentWhenActive="page" [routerLinkActiveOptions]="{ exact: item.exacto }">{{ item.texto }}</a>
                  @if (tieneSubmenu(item.ruta)) {
                    <button #botonSub type="button" class="boton boton-sub" aria-controls="submenu-transparencia" [attr.aria-expanded]="submenuAbierto()" (click)="alternarSubmenu()">
                      <app-icono-sitio nombre="abajo" />
                      <span class="solo-lectores">Categorías de Transparencia</span>
                    </button>
                    <div id="submenu-transparencia" class="submenu" [hidden]="!submenuAbierto()">
                      @for (c of columnas(); track c.grupo?.id ?? 'otras') {
                        <div class="col">
                          @if (c.grupo; as g) {
                            <a class="grupo" [routerLink]="ruta(g.slug)" routerLinkActive="activo" ariaCurrentWhenActive="page">{{ g.nombre }}</a>
                          } @else {
                            <span class="grupo-sin-enlace">Otras secciones</span>
                          }
                          <ul>
                            @for (cat of c.categorias; track cat.id) {
                              <li><a [routerLink]="ruta(cat.slug)" routerLinkActive="activo" ariaCurrentWhenActive="page">{{ cat.nombre }}</a></li>
                            }
                          </ul>
                        </div>
                      }
                    </div>
                  }
                </li>
              }
            </ul>
          </nav>
          <button #botonBuscar type="button" class="boton" aria-controls="buscador-sitio" [attr.aria-expanded]="buscadorAbierto()" (click)="alternarBuscador()">
            <app-icono-sitio nombre="buscar" />
            <span class="solo-lectores">Buscar en el sitio</span>
          </button>
          <button #botonMenu type="button" class="boton boton-menu" aria-controls="menu-principal" [attr.aria-expanded]="menuAbierto()" (click)="alternarMenu()">
            <app-icono-sitio [nombre]="menuAbierto() ? 'cerrar' : 'menu'" />
            <span class="solo-lectores">{{ menuAbierto() ? 'Cerrar menú' : 'Abrir menú' }}</span>
          </button>
        </div>
      </div>
      @if (buscadorAbierto()) {
        <div class="buscador" id="buscador-sitio">
          <form role="search" aria-label="Buscar en el sitio" (ngSubmit)="buscar()">
            <div class="campo">
              <label for="buscar-sitio">Buscar documentos y publicaciones</label>
              <input #campoBuscar id="buscar-sitio" name="q" type="search" autocomplete="off" [(ngModel)]="consulta" />
            </div>
            <button type="submit" class="btn btn-primario">Buscar</button>
          </form>
        </div>
      }
    </header>
  `,
})
export class CabeceraPublica {
  private readonly router = inject(Router);
  private readonly anfitrion = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly modulos = inject(ModulosPublicos);
  private readonly botonSub = viewChild<ElementRef<HTMLButtonElement>>('botonSub');
  private readonly botonMenu = viewChild<ElementRef<HTMLButtonElement>>('botonMenu');
  private readonly botonBuscar = viewChild<ElementRef<HTMLButtonElement>>('botonBuscar');
  private readonly campoBuscar = viewChild<ElementRef<HTMLInputElement>>('campoBuscar');

  protected readonly items = MENU_PUBLICO;
  protected readonly menuAbierto = signal(false);
  protected readonly submenuAbierto = signal(false);
  /** Grupos y categorías con documentos. Vacío mientras carga o si la API falla: entonces queda solo el enlace simple. */
  protected readonly columnas = computed(() => columnasTransparencia(this.modulos.arbol()));
  protected readonly buscadorAbierto = signal(false);
  protected consulta = '';

  constructor() {
    this.modulos.cargar();
    // Al navegar se cierra todo, sin mover el foco (lo lleva al contenido el componente raíz).
    this.router.events
      .pipe(filter((e) => e instanceof NavigationEnd), takeUntilDestroyed())
      .subscribe(() => { this.menuAbierto.set(false); this.buscadorAbierto.set(false); this.submenuAbierto.set(false); });
  }

  protected tieneSubmenu(ruta: string): boolean {
    return ruta === RUTA_TRANSPARENCIA && this.columnas().length > 0;
  }

  protected ruta(slug: string): string {
    return rutaSeccion(slug);
  }

  protected alternarSubmenu(): void {
    this.submenuAbierto.update((v) => !v);
  }

  /** Clic fuera del ítem Transparencia: cierra el submenú. */
  protected alHacerClic(ev: Event): void {
    if (!this.submenuAbierto()) return;
    const zona = this.anfitrion.nativeElement.querySelector('li.item-sub');
    if (!zona || !zona.contains(ev.target as Node)) this.submenuAbierto.set(false);
  }

  /** El foco sale del ítem (y va a otro elemento): cierra el submenú. */
  protected alSalirElFoco(ev: FocusEvent): void {
    const zona = ev.currentTarget as HTMLElement;
    const destino = ev.relatedTarget as Node | null;
    if (this.submenuAbierto() && destino && !zona.contains(destino)) this.submenuAbierto.set(false);
  }

  protected alternarMenu(): void {
    this.menuAbierto.update((v) => !v);
    if (!this.menuAbierto()) this.submenuAbierto.set(false);
  }

  protected alternarBuscador(): void {
    const abrir = !this.buscadorAbierto();
    this.buscadorAbierto.set(abrir);
    if (abrir) setTimeout(() => this.campoBuscar()?.nativeElement.focus());
  }

  /** Escape cierra lo abierto y devuelve el foco al botón que lo abrió. */
  protected cerrarTodo(): void {
    if (this.submenuAbierto()) {
      this.submenuAbierto.set(false);
      this.botonSub()?.nativeElement.focus();
    } else if (this.buscadorAbierto()) {
      this.buscadorAbierto.set(false);
      this.botonBuscar()?.nativeElement.focus();
    } else if (this.menuAbierto()) {
      this.menuAbierto.set(false);
      this.botonMenu()?.nativeElement.focus();
    }
  }

  protected buscar(): void {
    const q = this.consulta.trim();
    void this.router.navigate(['/transparencia'], { queryParams: q ? { q } : {} });
  }
}
