import { DOCUMENT } from '@angular/common';
import { ChangeDetectionStrategy, Component, ElementRef, OnDestroy, computed, effect, inject, signal, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { filter } from 'rxjs';
import { ModulosPublicos } from '../../features/publico/modulos-publicos';
import { columnasTransparencia } from '../util/columnas-transparencia';
import { rutaSeccion } from '../util/ruta-seccion';
import { IconoSitio } from './icono-sitio';
import { MENU_PUBLICO } from './menu-publico';

const RUTA_TRANSPARENCIA = '/transparencia';
const FOCALIZABLES = 'a[href], button:not([disabled])';

/**
 * Cabecera del sitio público: barra blanca con filete tricolor, nombre en texto (el lugar queda libre en `.marca` para sumar el
 * escudo cuando haya material aprobado), menú con página activa y, en PC, submenú de Transparencia con los grupos de la API.
 * En pantallas chicas el menú abre a pantalla completa (diálogo modal con foco atrapado, Escape y retorno del foco).
 * El submenú es un botón con aria-expanded, sin depender del cursor.
 */
@Component({
  selector: 'app-cabecera-publica',
  imports: [RouterLink, RouterLinkActive, IconoSitio],
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '(document:click)': 'alHacerClic($event)', '(keydown.escape)': 'cerrarTodo()' },
  styles: `
    :host { display: block; position: relative; z-index: 20; }
    .filete { height: 6px; background: linear-gradient(var(--color-rojo) 0 2px, #fff 2px 4px, var(--color-azul-bandera) 4px 6px); }
    .cab { background: #fff; color: var(--color-texto); border-bottom: 1px solid var(--color-linea); }
    .interior { max-width: var(--ancho-publico); margin: 0 auto; padding: 0 var(--margen-pagina); display: flex; align-items: center; justify-content: space-between; gap: var(--sp-5); min-height: 4.25rem; }
    .marca { margin: 0; }
    .marca a, .marca > span { display: flex; align-items: center; gap: var(--sp-3); color: var(--color-profundo); text-decoration: none; line-height: 1.15; padding: 0; }
    .escudo-caja { --e: 4rem; position: relative; flex: none; width: calc(var(--e) * .797); height: calc(var(--e) * .836); }
    .escudo { position: absolute; width: var(--e); height: var(--e); left: calc(var(--e) * -.0996); top: calc(var(--e) * -.0684); object-fit: contain; }
    .marca-texto { display: block; }
    .marca small { display: block; font-size: .8125rem; font-weight: 500; color: var(--color-texto-suave); }
    .marca strong { display: block; font-size: 1.375rem; font-weight: 700; letter-spacing: -.01em; color: var(--color-profundo); white-space: nowrap; }
    .separador { width: 1px; height: 2rem; flex: none; background: var(--color-linea); }
    /* El PNG del mandato (512x170) trae margen transparente: el dibujo ocupa x 32-479 e y 39-134. La caja mide solo el dibujo. */
    .mandato-caja { --h: min(4.9rem, calc((100vw - 11.4rem) / 2.63)); position: relative; flex: none; width: calc(var(--h) * 2.6294); height: calc(var(--h) * .5588); }
    .mandato { position: absolute; display: block; height: var(--h); width: auto; left: calc(var(--h) * -.1882); top: calc(var(--h) * -.2294); max-width: none; }
    /* El nombre queda en el DOM pero oculto: el escudo ya lo dice y el espacio es del logo del mandato. */
    .marca a .marca-texto { position: absolute; width: 1px; height: 1px; overflow: hidden; clip-path: inset(50%); white-space: nowrap; }
    @media (max-width: 47.99rem) { .separador { display: none; } .interior { padding: 0 .75rem; gap: var(--sp-2); } .marca a { gap: var(--sp-2); } }
    .menu-pc { display: none; }
    .menu-pc ul { list-style: none; display: flex; gap: var(--sp-1); margin: 0; padding: 0; }
    .menu-pc li { display: flex; align-items: center; }
    .menu-pc a { position: relative; display: inline-flex; align-items: center; min-height: 3rem; padding: 0 var(--sp-2); color: var(--color-texto); font-size: 1rem; font-weight: 500; text-decoration: none; }
    .menu-pc a::after { content: ''; position: absolute; left: var(--sp-2); right: var(--sp-2); bottom: .5rem; height: 2px; background: var(--color-rojo); transform: scaleX(0); transform-origin: left; }
    .menu-pc a:hover::after, .menu-pc a.activo::after { transform: scaleX(1); }
    .menu-pc a.activo { font-weight: 600; color: var(--color-profundo); }
    .menu-pc li.con-sub > a { padding-right: var(--sp-1); }
    .menu-pc li.con-sub > a::after { right: var(--sp-1); }
    .boton-sub { display: inline-flex; align-items: center; justify-content: center; min-width: var(--alto-toque); min-height: var(--alto-toque); padding: 0; color: var(--color-texto); background: none; border: 0; cursor: pointer; }
    .boton-sub[aria-expanded='true'] app-icono-sitio { transform: rotate(180deg); }
    @media (prefers-reduced-motion: no-preference) {
      .boton-sub app-icono-sitio, .n1 app-icono-sitio { transition: transform .2s ease; }
      .menu-pc a::after { transition: transform 180ms ease; }
    }
    .submenu { position: absolute; left: 0; right: 0; top: 100%; z-index: 30; background: #fff; color: var(--color-texto); border-top: 1px solid var(--color-linea); border-bottom: 1px solid var(--color-linea); box-shadow: 0 8px 16px -12px rgb(31 26 25 / .25); max-height: calc(100vh - 6rem); overflow-y: auto; }
    .submenu[hidden] { display: none; }
    .submenu .interior { display: grid; grid-template-columns: repeat(auto-fit, minmax(min(16rem, 100%), 1fr)); align-items: start; gap: var(--sp-5) var(--sp-7); padding-top: var(--sp-5); padding-bottom: var(--sp-6); }
    .submenu ul { display: block; }
    .menu-pc .submenu a { display: flex; align-items: center; min-height: 2.75rem; margin: 0; padding: 0; color: var(--color-texto); border-bottom: 1px solid var(--color-linea); overflow-wrap: anywhere; }
    .menu-pc .submenu a::after { display: none; }
    .menu-pc .submenu li:last-child a { border-bottom: 0; }
    .menu-pc .submenu a:hover { text-decoration: underline; text-decoration-color: var(--color-rojo); text-underline-offset: 4px; }
    .menu-pc .submenu a.activo { font-weight: 600; color: var(--color-primario); }
    .menu-pc .submenu a.grupo, .grupo-sin-enlace { display: flex; align-items: center; min-height: 2.75rem; font-weight: 600; font-size: 1.0625rem; color: var(--color-profundo); border-bottom: 1px solid var(--color-linea); }
    .btn-menu { display: inline-flex; align-items: center; gap: var(--sp-1); min-height: 3rem; min-width: 3rem; padding: 0 var(--sp-2); font: inherit; font-weight: 600; color: var(--color-profundo); background: none; border: 1px solid var(--color-linea); border-radius: var(--radio); cursor: pointer; }
    .btn-menu:hover { background: var(--color-superficie); }
    @media (min-width: 68rem) { .menu-pc { display: block; } .btn-menu { display: none; } }
    @media (min-width: 48rem) { .interior { min-height: 5.25rem; } .escudo-caja { --e: 5.53rem; } .mandato-caja { --h: 7.38rem; } .separador { height: 2.75rem; } }

    .menu { position: fixed; inset: 0; z-index: 40; overflow-y: auto; background: #fff; color: var(--color-texto); }
    .menu-cab { background: #fff; border-bottom: 1px solid var(--color-linea); }
    .menu-lista { max-width: var(--ancho-publico); margin: 0 auto; padding: 0 var(--margen-pagina) var(--sp-7); }
    .menu-lista > ul { list-style: none; margin: 0; padding: 0; }
    .menu-lista > ul > li { border-bottom: 1px solid var(--color-linea); }
    .n1 { display: flex; width: 100%; align-items: center; justify-content: space-between; min-height: 4rem; padding: 0; font: inherit; font-size: 1.375rem; font-weight: 600; color: var(--color-profundo); background: none; border: 0; text-align: left; text-decoration: none; cursor: pointer; }
    .n1.activo { color: var(--color-primario); box-shadow: inset 3px 0 0 var(--color-rojo); padding-left: var(--sp-3); }
    .n1[aria-expanded='true'] app-icono-sitio { transform: rotate(180deg); }
    .sub-movil { padding: 0 0 var(--sp-4); }
    .sub-movil[hidden] { display: none; }
    .sub-movil h3 { font-size: var(--fs-chico); font-weight: 600; color: var(--color-texto-suave); margin: var(--sp-4) 0 0; }
    .sub-movil ul { list-style: none; margin: 0; padding: 0; }
    .sub-movil a { display: flex; align-items: center; min-height: 3rem; font-size: 1.0625rem; color: var(--color-texto); text-decoration: none; overflow-wrap: anywhere; }
    .sub-movil a:hover { text-decoration: underline; }
    .sub-movil a.activo, .sub-movil a.todo { font-weight: 600; color: var(--color-primario); }
    @media (min-width: 68rem) { .menu { display: none; } }
  `,
  template: `
    <header class="cab">
      <div class="filete" aria-hidden="true"></div>
      <div class="interior">
        <p class="marca">
          <a routerLink="/" aria-label="Municipalidad de Puerto Adela, inicio">
            <span class="escudo-caja"><img class="escudo" src="/imagenes/escudo-puerto-adela-160-f284d626.webp" alt="Escudo de la Municipalidad de Puerto Adela" width="160" height="160" /></span>
            <span class="marca-texto">
              <small>Municipalidad de</small>
              <strong>Puerto Adela</strong>
            </span>
            <span class="separador" aria-hidden="true"></span>
            <span class="mandato-caja"><img class="mandato" src="/imagenes/logo-administracion-400-9762607e.webp" alt="Administración Municipal 2026–2031" width="400" height="133" /></span>
          </a>
        </p>
        <nav id="menu-principal" class="menu-pc" aria-label="Principal">
          <ul>
            @for (item of items; track item.ruta) {
              <li [class.con-sub]="tieneSubmenu(item.ruta)" (focusout)="alSalirElFoco($event)">
                <a [routerLink]="item.ruta" routerLinkActive="activo" ariaCurrentWhenActive="page" [routerLinkActiveOptions]="{ exact: item.exacto }">{{ item.texto }}</a>
                @if (tieneSubmenu(item.ruta)) {
                  <button #botonSub type="button" class="boton-sub" aria-controls="submenu-transparencia" [attr.aria-expanded]="submenuAbierto()" (click)="alternarSubmenu()">
                    <app-icono-sitio nombre="abajo" />
                    <span class="solo-lectores">Categorías de Transparencia</span>
                  </button>
                }
              </li>
            }
          </ul>
          @if (columnas().length > 0) {
            <div id="submenu-transparencia" class="submenu" [hidden]="!submenuAbierto()">
              <div class="interior">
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
            </div>
          }
        </nav>
        <button #botonMenu type="button" class="btn-menu" aria-haspopup="dialog" aria-controls="menu-movil" [attr.aria-expanded]="menuAbierto()" (click)="abrirMenu()">
          Menú <app-icono-sitio nombre="menu" />
        </button>
      </div>
    </header>

    @if (menuAbierto()) {
      <div #menu id="menu-movil" class="menu" role="dialog" aria-modal="true" aria-label="Menú principal" (keydown)="atraparFoco($event)">
        <div class="filete" aria-hidden="true"></div>
        <div class="menu-cab">
          <div class="interior">
            <span class="marca"><span><small>Municipalidad de</small><strong>Puerto Adela</strong></span></span>
            <button #botonCerrar type="button" class="btn-menu" (click)="cerrarMenu()">Cerrar <app-icono-sitio nombre="cerrar" /></button>
          </div>
        </div>
        <nav class="menu-lista" aria-label="Menú móvil">
          <ul>
            @for (item of items; track item.ruta) {
              <li>
                @if (tieneSubmenu(item.ruta)) {
                  <button type="button" class="n1" aria-controls="submenu-transparencia-movil" [attr.aria-expanded]="submenuMovilAbierto()" (click)="submenuMovilAbierto.set(!submenuMovilAbierto())">
                    {{ item.texto }} <app-icono-sitio nombre="abajo" />
                  </button>
                  <div id="submenu-transparencia-movil" class="sub-movil" [hidden]="!submenuMovilAbierto()">
                    <a class="todo" [routerLink]="item.ruta">Ver todo Transparencia</a>
                    @for (c of columnas(); track c.grupo?.id ?? 'otras') {
                      <h3>{{ c.grupo?.nombre ?? 'Otras secciones' }}</h3>
                      <ul>
                        @for (cat of c.categorias; track cat.id) {
                          <li><a [routerLink]="ruta(cat.slug)" routerLinkActive="activo" ariaCurrentWhenActive="page">{{ cat.nombre }}</a></li>
                        }
                      </ul>
                    }
                  </div>
                } @else {
                  <a class="n1" [routerLink]="item.ruta" routerLinkActive="activo" ariaCurrentWhenActive="page" [routerLinkActiveOptions]="{ exact: item.exacto }">{{ item.texto }}</a>
                }
              </li>
            }
          </ul>
        </nav>
      </div>
    }
  `,
})
export class CabeceraPublica implements OnDestroy {
  private readonly router = inject(Router);
  private readonly anfitrion = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly modulos = inject(ModulosPublicos);
  private readonly documento = inject(DOCUMENT);
  private readonly botonSub = viewChild<ElementRef<HTMLButtonElement>>('botonSub');
  private readonly botonMenu = viewChild<ElementRef<HTMLButtonElement>>('botonMenu');
  private readonly botonCerrar = viewChild<ElementRef<HTMLButtonElement>>('botonCerrar');
  private readonly menu = viewChild<ElementRef<HTMLElement>>('menu');

  protected readonly items = MENU_PUBLICO;
  protected readonly menuAbierto = signal(false);
  protected readonly submenuAbierto = signal(false);
  protected readonly submenuMovilAbierto = signal(false);
  /** Grupos y categorías con documentos. Vacío mientras carga o si la API falla: entonces queda solo el enlace simple. */
  protected readonly columnas = computed(() => columnasTransparencia(this.modulos.arbol()));

  constructor() {
    this.modulos.cargar();
    // Al navegar se cierra todo, sin mover el foco (lo lleva al contenido el componente raíz).
    this.router.events
      .pipe(filter((e) => e instanceof NavigationEnd), takeUntilDestroyed())
      .subscribe(() => { this.soltarMenu(); this.submenuAbierto.set(false); });
    // Con el menú abierto la página de atrás no se desplaza; el foco va al botón Cerrar.
    effect(() => {
      if (this.menuAbierto()) {
        this.documento.body.style.overflow = 'hidden';
        setTimeout(() => this.botonCerrar()?.nativeElement.focus());
      }
    });
  }

  ngOnDestroy(): void {
    this.documento.body.style.overflow = '';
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

  /** Clic fuera del ítem Transparencia y de su panel: cierra el submenú. */
  protected alHacerClic(ev: Event): void {
    if (!this.submenuAbierto()) return;
    const raiz = this.anfitrion.nativeElement;
    const zona = raiz.querySelector('li.con-sub');
    const panel = raiz.querySelector('#submenu-transparencia');
    const destino = ev.target as Node;
    if (!zona?.contains(destino) && !panel?.contains(destino)) this.submenuAbierto.set(false);
  }

  /** El foco sale del ítem y de su panel (y va a otro elemento): cierra el submenú. */
  protected alSalirElFoco(ev: FocusEvent): void {
    const destino = ev.relatedTarget as Node | null;
    if (!this.submenuAbierto() || !destino) return;
    const raiz = this.anfitrion.nativeElement;
    const zona = raiz.querySelector('li.con-sub');
    const panel = raiz.querySelector('#submenu-transparencia');
    if (!zona?.contains(destino) && !panel?.contains(destino)) this.submenuAbierto.set(false);
  }

  protected abrirMenu(): void {
    this.menuAbierto.set(true);
  }

  protected cerrarMenu(): void {
    this.soltarMenu();
    queueMicrotask(() => this.botonMenu()?.nativeElement.focus());
  }

  private soltarMenu(): void {
    this.menuAbierto.set(false);
    this.submenuMovilAbierto.set(false);
    this.documento.body.style.overflow = '';
  }

  /** Escape cierra lo abierto y devuelve el foco al botón que lo abrió. */
  protected cerrarTodo(): void {
    if (this.menuAbierto()) {
      this.cerrarMenu();
    } else if (this.submenuAbierto()) {
      this.submenuAbierto.set(false);
      this.botonSub()?.nativeElement.focus();
    }
  }

  /** Tab no sale del diálogo mientras está abierto. */
  protected atraparFoco(ev: KeyboardEvent): void {
    if (ev.key !== 'Tab') return;
    const dentro = Array.from(this.menu()?.nativeElement.querySelectorAll<HTMLElement>(FOCALIZABLES) ?? []).filter((e) => !e.closest('[hidden]'));
    if (dentro.length === 0) return;
    const primero = dentro[0];
    const ultimo = dentro[dentro.length - 1];
    const activo = this.documento.activeElement;
    if (ev.shiftKey && activo === primero) { ev.preventDefault(); ultimo.focus(); }
    else if (!ev.shiftKey && activo === ultimo) { ev.preventDefault(); primero.focus(); }
  }
}
