import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ArchivoPublico } from '../models/archivo-publico';
import { PublicacionPublicaResumen } from '../models/publicacion-publica-resumen';
import { ListaDocumentos } from './lista-documentos';

const archivo = (id: string, tipo: string, nombre = `${id}.${tipo}`): ArchivoPublico => ({ archivoId: id, orden: 1, etiqueta: null, nombre, tipoValidado: tipo, tamanoBytes: 1024, sha256: `huella-${id}` });
const pub = (id: string, extra: Partial<PublicacionPublicaResumen> = {}): PublicacionPublicaResumen => ({
  id, slugId: `${id}-s`, titulo: `Título ${id}`, resumen: null, tipoDocumento: 'nomina', dependencia: null, fechaDocumento: null, tipoPeriodo: 'mensual',
  anioPeriodo: 2026, numeroPeriodo: 9, version: 1, publicadoEnUtc: '2026-10-01T00:00:00Z', modulos: [], archivos: [], ...extra,
});

function crear(items: PublicacionPublicaResumen[], desde: string | null = null) {
  TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
  const fixture = TestBed.createComponent(ListaDocumentos);
  fixture.componentRef.setInput('items', items);
  fixture.componentRef.setInput('desde', desde);
  fixture.detectChanges();
  return { fixture, el: fixture.nativeElement as HTMLElement, http: TestBed.inject(HttpTestingController) };
}

const botonesVer = (el: HTMLElement) => Array.from(el.querySelectorAll('button')).filter((b) => b.getAttribute('aria-label')?.startsWith('Ver '));

describe('ListaDocumentos', () => {
  it('agrupa por año, con el mes en palabras y "Sin período informado" al final', () => {
    const { el } = crear([
      pub('a', { anioPeriodo: 2026, numeroPeriodo: 9 }),
      pub('b', { anioPeriodo: 2025, numeroPeriodo: 12 }),
      pub('c', { anioPeriodo: null, numeroPeriodo: null, tipoPeriodo: null }),
    ]);
    const titulos = Array.from(el.querySelectorAll('h2.anio')).map((h) => h.textContent!.trim());
    expect(titulos).toEqual(['2026', '2025', 'Sin período informado']);
    const datos = Array.from(el.querySelectorAll('.datos')).map((c) => c.textContent!.trim());
    expect(datos[0]).toMatch(/^Setiembre/);
    expect(datos[1]).toMatch(/^Diciembre/);
    expect(datos[2]).not.toMatch(/Sin /);
  });

  it('el enlace a la ficha lleva el parámetro desde', () => {
    const { el } = crear([pub('a')], '/nominas?anio=2026');
    expect(el.querySelector('a.titulo')!.getAttribute('href')).toBe('/publicaciones/a-s?desde=%2Fnominas%3Fanio%3D2026');
  });

  it('un PDF: Ver abre el visor desde la lista, Descargar apunta al archivo y Cerrar devuelve el foco', async () => {
    const { fixture, el } = crear([pub('a', { archivos: [archivo('f1', 'pdf', 'nomina.pdf')] })]);
    expect(el.querySelector('a[download]')!.getAttribute('href')).toBe('/api/publico/publicaciones/a/archivos/f1/descargar');
    const ver = botonesVer(el)[0];
    expect(ver.getAttribute('aria-label')).toBe('Ver nomina.pdf');
    ver.focus();
    ver.click();
    fixture.detectChanges();
    const dialogo = el.querySelector('[role="dialog"]') as HTMLElement;
    expect(dialogo).not.toBeNull();
    expect(dialogo.textContent).toContain('nomina.pdf');
    expect(dialogo.textContent).toContain('PDF');
    (dialogo.querySelector('button[aria-label="Cerrar"]') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(el.querySelector('[role="dialog"]')).toBeNull();
    expect(document.activeElement).toBe(ver);
  });

  it('un CSV: Ver abre el lector de CSV que pide su primera página', async () => {
    const { fixture, el, http } = crear([pub('a', { archivos: [archivo('f2', 'csv', 'datos.csv')] })]);
    botonesVer(el)[0].click();
    fixture.detectChanges();
    for (let i = 0; i < 50 && !el.querySelector('app-lector-csv'); i++) {
      await new Promise((r) => setTimeout(r, 20));
      fixture.detectChanges();
    }
    http.expectOne((r) => r.url === '/api/publico/publicaciones/a/archivos/f2/csv' && r.params.get('pagina') === '1').flush({
      archivoId: 'f2', codificacion: 'utf-8', separador: ',', encabezados: ['A'], filas: [['1']], pagina: 1, tamano: 50, totalFilas: 1, totalPaginas: 1,
    });
    fixture.detectChanges();
    expect(el.querySelector('[role="dialog"] tbody td')!.textContent).toBe('1');
  });

  it('PPTX: solo descarga, sin botón Ver', () => {
    const { el } = crear([pub('a', { archivos: [archivo('f3', 'pptx', 'presentacion.pptx')] })]);
    expect(botonesVer(el)).toHaveLength(0);
    expect(el.querySelector('a[download]')!.getAttribute('aria-label')).toBe('Descargar presentacion.pptx');
  });

  it('archivos repetidos (mismo sha256) se muestran y cuentan una sola vez', () => {
    const rep = { ...archivo('f2', 'pdf', 'copia.pdf'), sha256: 'huella-f1' };
    const { el } = crear([pub('a', { archivos: [archivo('f1', 'pdf', 'uno.pdf'), rep] })]);
    expect(el.querySelectorAll('a[download]').length).toBe(1);
    expect(el.textContent).not.toContain('Abrir');
  });

  it('Ver es la acción principal y Descargar la secundaria', () => {
    const { el } = crear([pub('a', { archivos: [archivo('f1', 'pdf', 'uno.pdf')] })]);
    const ver = botonesVer(el)[0];
    expect(ver.textContent!.trim()).toBe('Ver');
    expect(ver.classList.contains('principal')).toBe(true);
    expect(el.querySelector('a[download]')!.classList.contains('principal')).toBe(false);
  });

  it('varios archivos: "Abrir" lleva a la ficha, sin Ver ni Descargar en la fila', () => {
    const { el } = crear([pub('a', { archivos: [archivo('f1', 'pdf', 'uno.pdf'), archivo('f3', 'pptx', 'dos.pptx')] })], '/obras');
    const abrir = el.querySelector('a.principal') as HTMLAnchorElement;
    expect(abrir.textContent!.trim()).toBe('Abrir');
    expect(abrir.getAttribute('href')).toBe('/publicaciones/a-s?desde=%2Fobras');
    expect(abrir.getAttribute('aria-label')).toContain('Título a');
    expect(botonesVer(el)).toHaveLength(0);
    expect(el.querySelectorAll('a[download]')).toHaveLength(0);
  });

  it('con sección, un prefijo repetido se acorta y el nombre completo queda accesible; sin sección, título completo', () => {
    const items = [pub('a', { titulo: 'Nóminas – Setiembre 2026' })];
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    const fixture = TestBed.createComponent(ListaDocumentos);
    fixture.componentRef.setInput('items', items);
    fixture.componentRef.setInput('seccion', 'Nóminas');
    fixture.detectChanges();
    const a = (fixture.nativeElement as HTMLElement).querySelector('a.titulo')!;
    expect(a.textContent!.trim()).toBe('Setiembre');
    expect(a.getAttribute('aria-label')).toBe('Nóminas – Setiembre 2026');
    TestBed.resetTestingModule();
    const { el } = crear(items);
    expect(el.querySelector('a.titulo')!.textContent!.trim()).toBe('Nóminas – Setiembre 2026');
  });

  it('sin archivos lo dice', () => {
    const { el } = crear([pub('a')]);
    expect(el.textContent).toContain('Sin archivos');
  });

  it('publicación solo de imágenes: sin nombres, Ver ni Descargar; enlace claro a la ficha', () => {
    const { el } = crear([pub('a', { archivos: [archivo('i1', 'jpeg', 'foto1.jpg'), archivo('i2', 'png', 'foto2.png')] })], '/obras');
    expect(botonesVer(el)).toHaveLength(0);
    expect(el.querySelectorAll('a[download]')).toHaveLength(0);
        expect(el.textContent).not.toContain('foto1');
    expect(el.textContent).not.toContain('Sin archivos');
    const enlace = el.querySelector('a.accion[aria-label*=" de "]')!;
    expect(enlace.getAttribute('href')).toBe('/publicaciones/a-s?desde=%2Fobras');
    expect(enlace.getAttribute('aria-label')).toBe('Ver imágenes de Título a');
  });

  it('solo video: sin Ver ni Descargar; enlace "Ver video" a la ficha', () => {
    const { el } = crear([pub('a', { archivos: [archivo('v1', 'mp4', 'clip.mp4')] })]);
    expect(botonesVer(el)).toHaveLength(0);
    expect(el.querySelectorAll('a[download]')).toHaveLength(0);
    expect(el.textContent).not.toContain('clip');
    const enlace = el.querySelector('a.accion[aria-label*=" de "]')!;
    expect(enlace.textContent!.trim()).toBe('Ver video');
    expect(enlace.getAttribute('aria-label')).toBe('Ver video de Título a');
  });

  it('fotos y video: enlace "Ver fotos y video"', () => {
    const { el } = crear([pub('a', { archivos: [archivo('i1', 'jpeg', 'f.jpg'), archivo('v1', 'mp4', 'clip.mp4')] })]);
    expect(el.querySelector('a.accion[aria-label*=" de "]')!.textContent!.trim()).toBe('Ver fotos y video');
    expect(botonesVer(el)).toHaveLength(0);
  });

  it('pdf con video: el video no figura entre los archivos de la fila', () => {
    const { el } = crear([pub('a', { archivos: [archivo('f1', 'pdf', 'acta.pdf'), archivo('v1', 'mp4', 'clip.mp4')] })]);
    expect(botonesVer(el).map((b) => b.getAttribute('aria-label'))).toEqual(['Ver acta.pdf']);
    expect(el.textContent).not.toContain('clip');
  });

  it('publicación mixta: solo los archivos que no son imagen conservan Ver y Descargar', () => {
    const { el } = crear([pub('a', { archivos: [archivo('f1', 'pdf', 'acta.pdf'), archivo('i1', 'jpeg', 'foto1.jpg'), archivo('i2', 'jpeg', 'foto2.jpg')] })]);
        expect(Array.from(el.querySelectorAll('a[download]')).map((a) => a.getAttribute('aria-label'))).toEqual(['Descargar acta.pdf']);
    expect(botonesVer(el).map((b) => b.getAttribute('aria-label'))).toEqual(['Ver acta.pdf']);
    expect(el.querySelector('a.principal')).toBeNull();
  });
});
