import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ContextoVisor } from './contexto-visor';
import { VisorDocumentoModal } from './visor-documento-modal';

const ctx = (tipo: string): ContextoVisor => ({ nombre: 'Nómina marzo', tipoValidado: tipo, tamanoBytes: 2048, urlVer: '/v?disposicion=inline', urlDescarga: '/d' });

@Component({
  imports: [VisorDocumentoModal],
  template: `
    <main><button id="origen" type="button" (click)="abrir($event)">Ver</button></main>
    @if (abierto()) { <app-visor-documento [contexto]="contexto()" [origen]="origen" (cerrado)="abierto.set(false)" /> }
  `,
})
class Anfitrion {
  readonly abierto = signal(false);
  readonly contexto = signal(ctx('xlsx'));
  origen: HTMLElement | null = null;
  abrir(ev: Event) { this.origen = ev.currentTarget as HTMLElement; this.abierto.set(true); }
}

async function abrir(tipo = 'xlsx') {
  const f = TestBed.createComponent(Anfitrion);
  document.body.appendChild(f.nativeElement);
  f.componentInstance.contexto.set(ctx(tipo));
  f.detectChanges();
  const origen = f.nativeElement.querySelector('#origen') as HTMLButtonElement;
  origen.focus();
  origen.click();
  f.detectChanges();
  for (let i = 0; i < 100 && !document.querySelector('app-lector-sin-vista, app-lector-imagen, app-lector-video'); i++) {
    await new Promise((r) => setTimeout(r, 20));
    f.detectChanges();
  }
  return { f, origen, panel: () => document.querySelector('[role="dialog"]') as HTMLElement };
}

describe('VisorDocumentoModal', () => {
  afterEach(() => { document.body.innerHTML = ''; document.documentElement.style.overflow = ''; });

  it('semántica: role=dialog, aria-modal, título y descripción asociados, nombre y tamaño', async () => {
    const { panel } = await abrir();
    const p = panel();
    expect(p.getAttribute('aria-modal')).toBe('true');
    const titulo = document.getElementById(p.getAttribute('aria-labelledby')!)!;
    expect(titulo.textContent).toContain('Nómina marzo');
    expect(document.getElementById(p.getAttribute('aria-describedby')!)!.textContent).toContain('2,0 KB');
    expect(p.querySelectorAll('header').length).toBe(1);
    expect(p.querySelector('footer')).toBeNull();
  });

  it('Descargar y Cerrar siempre visibles; descargar apunta a la URL de descarga', async () => {
    const { panel } = await abrir();
    const enlace = panel().querySelector('header a') as HTMLAnchorElement;
    expect(enlace.getAttribute('href')).toBe('/d');
    expect(enlace.hasAttribute('download')).toBe(true);
    expect(enlace.getAttribute('aria-label')).toBe('Descargar Nómina marzo');
    expect(enlace.getAttribute('title')).toBe('Descargar');
    const cerrar = panel().querySelector('header button[aria-label="Cerrar"]') as HTMLButtonElement;
    expect(cerrar.getAttribute('title')).toBe('Cerrar');
    for (const b of [enlace, cerrar]) {
      expect(b.textContent!.trim()).toBe('');
      expect(b.querySelector('svg')?.getAttribute('aria-hidden')).toBe('true');
    }
  });

  it('formato sin vista muestra el mensaje y mantiene la descarga', async () => {
    const { panel } = await abrir('pptx');
    expect(panel().textContent).toContain('Este formato no se puede previsualizar');
    expect(panel().querySelector('header a[download]')).not.toBeNull();
  });

  it('elige el lector por tipo: imagen usa <img> y video usa <video>', async () => {
    const a = await abrir('svg');
    expect(a.panel().querySelector('img')).not.toBeNull();
    a.f.destroy();
    document.body.innerHTML = '';
    const b = await abrir('mp4');
    expect(b.panel().querySelector('video')).not.toBeNull();
  });

  it('el foco entra al diálogo, se atrapa con Tab/Shift+Tab y el fondo queda inerte', async () => {
    const { panel, origen } = await abrir();
    expect(document.activeElement).toBe(panel());
    const botones = panel().querySelectorAll<HTMLElement>('header a, header button');
    const ultimo = botones[botones.length - 1];
    ultimo.focus();
    const tab = new KeyboardEvent('keydown', { key: 'Tab', bubbles: true, cancelable: true });
    ultimo.dispatchEvent(tab);
    expect(tab.defaultPrevented).toBe(true);
    expect(panel().contains(document.activeElement)).toBe(true);
    expect(document.activeElement).not.toBe(ultimo);
    const atras = new KeyboardEvent('keydown', { key: 'Tab', shiftKey: true, bubbles: true, cancelable: true });
    (document.activeElement as HTMLElement).dispatchEvent(atras);
    expect(panel().contains(document.activeElement)).toBe(true);
    expect(origen.closest('main')!.hasAttribute('inert')).toBe(true);
    origen.focus();
    expect(panel().contains(document.activeElement)).toBe(true);
  });

  it('bloquea el scroll de fondo y lo restablece al cerrar', async () => {
    const { f } = await abrir();
    expect(document.documentElement.style.overflow).toBe('hidden');
    f.componentInstance.abierto.set(false);
    f.detectChanges();
    expect(document.documentElement.style.overflow).toBe('');
  });

  it('Escape cierra y devuelve el foco al botón de origen; quita lo inerte', async () => {
    const { f, origen, panel } = await abrir();
    panel().dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true, cancelable: true }));
    f.detectChanges();
    expect(document.querySelector('[role="dialog"]')).toBeNull();
    expect(document.activeElement).toBe(origen);
    expect(origen.closest('main')!.hasAttribute('inert')).toBe(false);
  });

  it('si el foco se pierde (queda en body), Escape cierra y Tab devuelve el foco al diálogo', async () => {
    const a = await abrir();
    (document.activeElement as HTMLElement).blur();
    expect(document.activeElement).toBe(document.body);
    const tab = new KeyboardEvent('keydown', { key: 'Tab', bubbles: true, cancelable: true });
    document.body.dispatchEvent(tab);
    expect(tab.defaultPrevented).toBe(true);
    expect(a.panel().contains(document.activeElement)).toBe(true);
    (document.activeElement as HTMLElement).blur();
    document.body.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true, cancelable: true }));
    a.f.detectChanges();
    expect(document.querySelector('[role="dialog"]')).toBeNull();
  });

  it('el botón Cerrar y el clic en el fondo cierran', async () => {
    const a = await abrir();
    (a.panel().querySelector('header button[aria-label="Cerrar"]') as HTMLButtonElement).click();
    a.f.detectChanges();
    expect(document.querySelector('[role="dialog"]')).toBeNull();
    a.f.destroy(); document.body.innerHTML = '';
    const b = await abrir();
    (document.querySelector('.fondo') as HTMLElement).click();
    b.f.detectChanges();
    expect(document.querySelector('[role="dialog"]')).toBeNull();
  });

  it('al cerrar se destruye el lector (libera recursos)', async () => {
    const { f } = await abrir('mp4');
    const pausa = vi.spyOn(HTMLMediaElement.prototype, 'pause').mockImplementation(() => undefined);
    vi.spyOn(HTMLMediaElement.prototype, 'load').mockImplementation(() => undefined);
    f.componentInstance.abierto.set(false);
    f.detectChanges();
    expect(pausa).toHaveBeenCalled();
    vi.restoreAllMocks();
  });
});
