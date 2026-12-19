import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { CabeceraPublica } from './cabecera-publica';

@Component({ template: '' })
class Vacia {}

const mod = (id: string, parentId: string | null, orden: number, total: number) =>
  ({ id, parentId, slug: id, nombre: `N-${id}`, descripcion: null, orden, totalPublicaciones: total });

const MODULOS = [
  mod('leyes', null, 1, 5), mod('ley-a', 'leyes', 1, 3), mod('ley-b', 'leyes', 2, 2), mod('ley-vacia', 'leyes', 3, 0),
  mod('rendicion', null, 2, 1), mod('fonacide', 'rendicion', 1, 1),
  mod('suelto', null, 3, 4),
  mod('noticias-y-actividades', null, 4, 9),
];

async function crear(modulos: unknown[] | 'error' | null = null) {
  TestBed.configureTestingModule({
    providers: [
      provideRouter([
        { path: '', component: Vacia }, { path: 'servicios', component: Vacia }, { path: 'transparencia', component: Vacia }, { path: 'transparencia/:slug', component: Vacia },
      ]),
      provideHttpClient(), provideHttpClientTesting(),
    ],
  });
  const fixture = TestBed.createComponent(CabeceraPublica);
  document.body.appendChild(fixture.nativeElement);
  fixture.detectChanges();
  const http = TestBed.inject(HttpTestingController);
  if (modulos === 'error') http.expectOne('/api/publico/modulos').flush('x', { status: 500, statusText: 'Error' });
  else if (modulos) http.expectOne('/api/publico/modulos').flush(modulos);
  fixture.detectChanges();
  return { fixture, el: fixture.nativeElement as HTMLElement, router: TestBed.inject(Router), http };
}

describe('CabeceraPublica', () => {
  it('muestra el nombre en texto y los seis enlaces del menú', async () => {
    const { el } = await crear();
    expect(el.textContent).toContain('Puerto Adela');
    const hrefs = Array.from(el.querySelectorAll('nav a')).map((a) => a.getAttribute('href'));
    expect(hrefs).toEqual(['/', '/servicios', '/noticias', '/autoridades', '/transparencia', '/contacto']);
    expect(el.querySelector('button[aria-controls="submenu-transparencia"]')).toBeNull();
    const escudo = el.querySelector('img.escudo') as HTMLImageElement | null;
    expect(escudo).not.toBeNull();
    expect(escudo?.getAttribute('src')).toBe('/imagenes/escudo-puerto-adela-160-f284d626.webp');
    expect(escudo?.getAttribute('alt')).toBe('Escudo de la Municipalidad de Puerto Adela');
  });

  it('muestra el escudo y, junto a él, el logo del mandato con proporción original dentro del enlace a inicio', async () => {
    const { el } = await crear();
    const enlace = el.querySelector('.marca a') as HTMLAnchorElement;
    expect(enlace.getAttribute('aria-label')).toBe('Municipalidad de Puerto Adela, inicio');
    const logo = enlace.querySelector('img.mandato') as HTMLImageElement;
    expect(logo.getAttribute('src')).toBe('/imagenes/logo-administracion-400-9762607e.webp');
    expect(logo.getAttribute('alt')).toBe('Administración Municipal 2026–2031');
    expect(logo.getAttribute('width')).toBe('400');
    expect(logo.getAttribute('height')).toBe('133');
    const imgs = Array.from(enlace.querySelectorAll('img')).map((i) => i.className);
    expect(imgs).toEqual(['escudo', 'mandato']);
  });

  it('lleva el filete tricolor decorativo arriba, oculto a lectores de pantalla', async () => {
    const { el } = await crear();
    const filete = el.querySelector('header .filete');
    expect(filete?.getAttribute('aria-hidden')).toBe('true');
    expect(el.querySelector('header')?.firstElementChild).toBe(filete);
  });

  it('marca la página activa con aria-current', async () => {
    const { fixture, el, router } = await crear();
    await router.navigateByUrl('/servicios');
    fixture.detectChanges();
    const activo = el.querySelector('nav a[aria-current="page"]');
    expect(activo?.textContent?.trim()).toBe('Servicios');
    expect(el.querySelectorAll('nav a[aria-current]').length).toBe(1);
  });

  it('menú móvil: diálogo a pantalla completa, foco en Cerrar, Escape devuelve el foco y navegar lo cierra', async () => {
    const { fixture, el, router } = await crear();
    const boton = el.querySelector('button[aria-controls="menu-movil"]') as HTMLButtonElement;
    boton.style.display = 'inline-flex'; // jsdom aplica el media query de PC: el botón quedaría oculto y no admitiría foco
    expect(boton.getAttribute('aria-expanded')).toBe('false');
    expect(el.querySelector('[role="dialog"]')).toBeNull();
    boton.focus();
    boton.click();
    fixture.detectChanges();
    (el.querySelector('[role="dialog"]') as HTMLElement).style.display = 'block'; // jsdom aplica el media query de PC
    (el.querySelector('[role="dialog"] .btn-menu') as HTMLElement).style.display = 'inline-flex';
    await fixture.whenStable();
    await new Promise((r) => setTimeout(r, 20));
    expect(boton.getAttribute('aria-expanded')).toBe('true');
    const dialogo = el.querySelector('[role="dialog"]') as HTMLElement;
    expect(dialogo.getAttribute('aria-modal')).toBe('true');
    expect(Array.from(dialogo.querySelectorAll('nav a')).map((a) => a.getAttribute('href'))).toEqual(['/', '/servicios', '/noticias', '/autoridades', '/transparencia', '/contacto']);
    expect(document.activeElement?.textContent).toContain('Cerrar');
    expect(document.body.style.overflow).toBe('hidden');

    (dialogo.querySelector('nav a') as HTMLElement).dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    fixture.detectChanges();
    await fixture.whenStable();
    expect(el.querySelector('[role="dialog"]')).toBeNull();
    expect(document.body.style.overflow).toBe('');
    expect(document.activeElement).toBe(boton);

    boton.click();
    fixture.detectChanges();
    await router.navigateByUrl('/servicios');
    fixture.detectChanges();
    expect(el.querySelector('[role="dialog"]')).toBeNull();
  });

  it('menú móvil: Tab da la vuelta dentro del diálogo', async () => {
    const { fixture, el } = await crear();
    (el.querySelector('button[aria-controls="menu-movil"]') as HTMLButtonElement).click();
    fixture.detectChanges();
    await fixture.whenStable();
    const dialogo = el.querySelector('[role="dialog"]') as HTMLElement;
    dialogo.style.display = 'block';
    (dialogo.querySelector('.btn-menu') as HTMLElement).style.display = 'inline-flex';
    const enlaces = Array.from(dialogo.querySelectorAll<HTMLElement>('a.n1, button.btn-menu'));
    const ultimo = enlaces[enlaces.length - 1];
    ultimo.focus();
    const ev = new KeyboardEvent('keydown', { key: 'Tab', bubbles: true, cancelable: true });
    dialogo.dispatchEvent(ev);
    expect(ev.defaultPrevented).toBe(true);
  });

  describe('submenú de Transparencia', () => {
    const boton = (el: HTMLElement) => el.querySelector('button[aria-controls="submenu-transparencia"]') as HTMLButtonElement;
    const panel = (el: HTMLElement) => el.querySelector('#submenu-transparencia') as HTMLElement;

    it('conserva el enlace a /transparencia y arma columnas por grupo sin noticias ni categorías vacías', async () => {
      const { el } = await crear(MODULOS);
      expect(el.querySelector('nav a[href="/transparencia"]')).not.toBeNull();
      expect(boton(el).getAttribute('aria-expanded')).toBe('false');
      expect(panel(el).hidden).toBe(true);
      const columnas = Array.from(panel(el).querySelectorAll('.col'));
      expect(columnas).toHaveLength(3);
      const enlaces = Array.from(panel(el).querySelectorAll('a')).map((a) => a.getAttribute('href'));
      expect(enlaces).toEqual([
        '/transparencia/leyes', '/transparencia/ley-a', '/transparencia/ley-b',
        '/transparencia/rendicion', '/transparencia/fonacide',
        '/transparencia/suelto',
      ]);
      expect(panel(el).textContent).not.toContain('N-ley-vacia');
      expect(panel(el).querySelector('a[href*="noticias"]')).toBeNull();
      expect(panel(el).querySelector('[role="menu"]')).toBeNull();
    });

    it('abre con clic o teclado (el botón es un button), Escape cierra y devuelve el foco', async () => {
      const { fixture, el } = await crear(MODULOS);
      (el.querySelector('.menu-pc') as HTMLElement).style.display = 'block'; // jsdom mide 1024 px y el menú de PC arranca en 68rem
      const b = boton(el);
      b.focus();
      b.click(); // Enter y Espacio sobre un button nativo disparan click
      fixture.detectChanges();
      expect(b.getAttribute('aria-expanded')).toBe('true');
      expect(panel(el).hidden).toBe(false);
      (panel(el).querySelector('a') as HTMLElement).focus();
      (panel(el).querySelector('a') as HTMLElement).dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
      fixture.detectChanges();
      expect(b.getAttribute('aria-expanded')).toBe('false');
      expect(document.activeElement).toBe(b);
    });

    it('cierra al hacer clic fuera, pero no al hacer clic dentro del ítem', async () => {
      const { fixture, el } = await crear(MODULOS);
      boton(el).click();
      fixture.detectChanges();
      panel(el).dispatchEvent(new MouseEvent('click', { bubbles: true }));
      fixture.detectChanges();
      expect(boton(el).getAttribute('aria-expanded')).toBe('true');
      document.body.dispatchEvent(new MouseEvent('click', { bubbles: true }));
      fixture.detectChanges();
      expect(boton(el).getAttribute('aria-expanded')).toBe('false');
    });

    it('cierra cuando el foco sale del ítem y al navegar', async () => {
      const { fixture, el, router } = await crear(MODULOS);
      const afuera = el.querySelector('nav a[href="/contacto"]') as HTMLElement;
      boton(el).click();
      fixture.detectChanges();
      boton(el).dispatchEvent(new FocusEvent('focusout', { bubbles: true, relatedTarget: afuera }));
      fixture.detectChanges();
      expect(boton(el).getAttribute('aria-expanded')).toBe('false');

      boton(el).click();
      fixture.detectChanges();
      await router.navigateByUrl('/transparencia/ley-a');
      fixture.detectChanges();
      expect(boton(el).getAttribute('aria-expanded')).toBe('false');
    });

    it('si la API falla queda el enlace simple y el resto del menú funciona', async () => {
      const { el } = await crear('error');
      expect(boton(el)).toBeNull();
      const hrefs = Array.from(el.querySelectorAll('nav a')).map((a) => a.getAttribute('href'));
      expect(hrefs).toEqual(['/', '/servicios', '/noticias', '/autoridades', '/transparencia', '/contacto']);
    });

    it('móvil: Transparencia es un acordeón dentro del menú a pantalla completa', async () => {
      const { fixture, el } = await crear(MODULOS);
      (el.querySelector('button[aria-controls="menu-movil"]') as HTMLButtonElement).click();
      fixture.detectChanges();
      const acordeon = el.querySelector('button[aria-controls="submenu-transparencia-movil"]') as HTMLButtonElement;
      const sub = el.querySelector('#submenu-transparencia-movil') as HTMLElement;
      expect(acordeon.getAttribute('aria-expanded')).toBe('false');
      expect(sub.hidden).toBe(true);
      acordeon.click();
      fixture.detectChanges();
      expect(acordeon.getAttribute('aria-expanded')).toBe('true');
      expect(sub.hidden).toBe(false);
      expect(Array.from(sub.querySelectorAll('a')).map((a) => a.getAttribute('href'))).toEqual([
        '/transparencia', '/transparencia/ley-a', '/transparencia/ley-b', '/transparencia/fonacide', '/transparencia/suelto',
      ]);
    });

    it('una sola petición de módulos aunque se cree otra cabecera', async () => {
      const { http } = await crear(MODULOS);
      const otra = TestBed.createComponent(CabeceraPublica);
      otra.detectChanges();
      http.expectNone('/api/publico/modulos');
    });
  });
});
