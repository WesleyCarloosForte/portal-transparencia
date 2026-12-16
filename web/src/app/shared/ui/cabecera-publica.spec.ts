import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { CabeceraPublica } from './cabecera-publica';

@Component({ template: '' })
class Vacia {}

async function crear() {
  TestBed.configureTestingModule({
    providers: [provideRouter([
      { path: '', component: Vacia }, { path: 'servicios', component: Vacia }, { path: 'transparencia', component: Vacia },
    ])],
  });
  const fixture = TestBed.createComponent(CabeceraPublica);
  document.body.appendChild(fixture.nativeElement);
  fixture.detectChanges();
  return { fixture, el: fixture.nativeElement as HTMLElement, router: TestBed.inject(Router) };
}

describe('CabeceraPublica', () => {
  it('muestra el nombre en texto, la franja y los seis enlaces del menú', async () => {
    const { el } = await crear();
    expect(el.textContent).toContain('Canindeyú, Paraguay');
    expect(el.textContent).toContain('Puerto Adela');
    const hrefs = Array.from(el.querySelectorAll('nav a')).map((a) => a.getAttribute('href'));
    expect(hrefs).toEqual(['/', '/servicios', '/noticias', '/autoridades', '/transparencia', '/contacto']);
    expect(el.querySelector('img')).toBeNull();
  });

  it('marca la página activa con aria-current', async () => {
    const { fixture, el, router } = await crear();
    await router.navigateByUrl('/servicios');
    fixture.detectChanges();
    const activo = el.querySelector('nav a[aria-current="page"]');
    expect(activo?.textContent?.trim()).toBe('Servicios');
    expect(el.querySelectorAll('nav a[aria-current]').length).toBe(1);
  });

  it('menú móvil: aria-expanded, Escape devuelve el foco y navegar lo cierra', async () => {
    const { fixture, el, router } = await crear();
    const boton = el.querySelector('button[aria-controls="menu-principal"]') as HTMLButtonElement;
    boton.style.display = 'inline-flex'; // jsdom no aplica el media query móvil: el botón queda oculto y no admitiría foco
    expect(boton.getAttribute('aria-expanded')).toBe('false');
    boton.click();
    fixture.detectChanges();
    expect(boton.getAttribute('aria-expanded')).toBe('true');
    expect(el.querySelector('nav')!.classList.contains('abierto')).toBe(true);

    (el.querySelector('nav a') as HTMLElement).dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    fixture.detectChanges();
    expect(boton.getAttribute('aria-expanded')).toBe('false');
    expect(document.activeElement).toBe(boton);

    boton.click();
    fixture.detectChanges();
    await router.navigateByUrl('/servicios');
    fixture.detectChanges();
    expect(boton.getAttribute('aria-expanded')).toBe('false');
  });

  it('el buscador se despliega y envía a /transparencia?q=', async () => {
    const { fixture, el, router } = await crear();
    const abrir = el.querySelector('button[aria-controls="buscador-sitio"]') as HTMLButtonElement;
    expect(el.querySelector('#buscar-sitio')).toBeNull();
    abrir.click();
    fixture.detectChanges();
    await fixture.whenStable();
    const campo = el.querySelector('#buscar-sitio') as HTMLInputElement;
    campo.value = ' ordenanza ';
    campo.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    (el.querySelector('.buscador form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    await fixture.whenStable();
    await new Promise((r) => setTimeout(r, 20));
    expect(router.url).toBe('/transparencia?q=ordenanza');
  });
});
