import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { Subject, throwError } from 'rxjs';
import { PaginaCsvPublica } from '../models/pagina-csv-publica';
import { RanuraControlesVisor } from './ranura-controles-visor';
import { ContextoVisor } from './contexto-visor';
import { LectorCsv } from './lector-csv';

const pagina = (p: number, filas: string[][], total = 120, tamano = 50): PaginaCsvPublica => ({
  archivoId: 'a-1', codificacion: 'utf-8', separador: ',', encabezados: ['Nombre', ''], filas, pagina: p, tamano,
  totalFilas: total, totalPaginas: Math.max(1, Math.ceil(total / tamano)),
});


function montarControles() {
  const plantilla = TestBed.inject(RanuraControlesVisor).plantilla();
  if (!plantilla) throw new Error('El lector no registró controles.');
  const vista = plantilla.createEmbeddedView({});
  const div = document.createElement('div');
  vista.rootNodes.forEach((n) => div.appendChild(n));
  return { div, refrescar: () => vista.detectChanges() };
}
const porEtiqueta = (d: HTMLElement, e: string) => d.querySelector(`[aria-label="${e}"]`) as HTMLButtonElement;

function crear(origen: ContextoVisor['cargarPaginaCsv']) {
  const contexto: ContextoVisor = { nombre: 'datos.csv', tipoValidado: 'csv', tamanoBytes: 10, urlVer: '/v', urlDescarga: '/d', cargarPaginaCsv: origen };
  TestBed.configureTestingModule({ providers: [RanuraControlesVisor] });
  const fixture = TestBed.createComponent(LectorCsv);
  fixture.componentRef.setInput('contexto', contexto);
  fixture.detectChanges();
  return fixture;
}
const el = (f: { nativeElement: HTMLElement }) => f.nativeElement;
const boton = (f: { nativeElement: HTMLElement }, texto: string) =>
  Array.from(f.nativeElement.querySelectorAll('button')).find((b) => b.textContent?.includes(texto)) as HTMLButtonElement;

describe('LectorCsv', () => {
  it('muestra cargando y luego tabla con total de filas y encabezado', () => {
    const s = new Subject<PaginaCsvPublica>();
    const f = crear(() => s);
    expect(el(f).textContent).toContain('Cargando datos');
    s.next(pagina(1, [['Ana', 'x'], ['Beto', 'y']]));
    f.detectChanges();
    expect(el(f).textContent).toContain('de 120');
    expect(el(f).querySelectorAll('thead th').length).toBe(2);
    expect(el(f).querySelectorAll('tbody tr').length).toBe(2);
    expect(el(f).querySelector('thead th:nth-child(2)')?.textContent).toContain('Columna 2');
  });

  it('las celdas con HTML se muestran como texto, sin crear elementos', () => {
    const malo = '<img src=x onerror=alert(1)><script>alert(2)</script>';
    const s = new Subject<PaginaCsvPublica>();
    const f = crear(() => s);
    s.next(pagina(1, [[malo, '=1+1']]));
    f.detectChanges();
    const td = el(f).querySelector('tbody td') as HTMLElement;
    expect(td.textContent).toBe(malo);
    expect(el(f).querySelector('tbody img, tbody script')).toBeNull();
  });

  it('pagina con servidor: siguiente pide pagina 2 y anterior vuelve', async () => {
    const llamadas: Array<[number, number]> = [];
    const f = crear((p, t) => { llamadas.push([p, t]); const s = new Subject<PaginaCsvPublica>(); queueMicrotask(() => { s.next(pagina(p, [['f' + p, 'x']])); s.complete(); }); return s; });
    await f.whenStable(); f.detectChanges();
    const c = montarControles(); c.refrescar();
    expect(llamadas).toEqual([[1, 50]]);
    expect(porEtiqueta(c.div, 'Página anterior').disabled).toBe(true);
    expect(c.div.textContent).toContain('1 / 3');
    porEtiqueta(c.div, 'Página siguiente').click();
    await f.whenStable(); f.detectChanges(); c.refrescar();
    expect(llamadas[1]).toEqual([2, 50]);
    expect(c.div.textContent).toContain('2 / 3');
    expect(porEtiqueta(c.div, 'Página anterior').disabled).toBe(false);
    expect(c.div.querySelector('button')?.textContent?.trim()).toBe('');
  });

  it('cambiar filas por página vuelve a la página 1 con el nuevo tamaño', async () => {
    const llamadas: Array<[number, number]> = [];
    const f = crear((p, t) => { llamadas.push([p, t]); const s = new Subject<PaginaCsvPublica>(); queueMicrotask(() => { s.next(pagina(p, [['x', 'y']], 120, t)); s.complete(); }); return s; });
    await f.whenStable(); f.detectChanges();
    const c = montarControles(); c.refrescar();
    const sel = c.div.querySelector('select') as HTMLSelectElement;
    sel.value = '100';
    sel.dispatchEvent(new Event('change'));
    await f.whenStable();
    expect(llamadas.at(-1)).toEqual([1, 100]);
  });

  it('vacío: archivo sin filas', () => {
    const s = new Subject<PaginaCsvPublica>();
    const f = crear(() => s);
    s.next(pagina(1, [], 0));
    f.detectChanges();
    expect(el(f).textContent).toContain('no tiene filas');
  });

  it.each([[400, 'no se puede mostrar como tabla'], [404, 'ya no está disponible'], [429, 'Hay muchas consultas en este momento, inténtalo en unos segundos'], [503, 'Hay muchas consultas en este momento, inténtalo en unos segundos']])('error %i con mensaje y reintento', (status, texto) => {
    let n = 0;
    const s = new Subject<PaginaCsvPublica>();
    const f = crear(() => { n++; return n === 1 ? throwError(() => new HttpErrorResponse({ status })) : s; });
    expect(el(f).querySelector('[role="alert"]')?.textContent).toContain(texto);
    boton(f, 'Reintentar').click();
    f.detectChanges();
    expect(n).toBe(2);
    s.next(pagina(1, [['a', 'b']]));
    f.detectChanges();
    expect(el(f).querySelector('tbody td')?.textContent).toBe('a');
  });

  it.each([
    ['413 con código', new HttpErrorResponse({ status: 413, error: { codigo: 'csv_demasiado_grande' } }), 'demasiado grande para verse en tabla'],
    ['413 sin cuerpo', new HttpErrorResponse({ status: 413 }), 'demasiado grande para verse en tabla'],
    ['422', new HttpErrorResponse({ status: 422 }), 'demasiadas columnas'],
  ])('%s: mensaje amable que invita a descargar, sin reintento', (_n, err, texto) => {
    const f = crear(() => throwError(() => err));
    const t = el(f).querySelector('[role="alert"]')?.textContent ?? '';
    expect(t).toContain(texto);
    expect(t).toContain('Descárguelo');
    expect(boton(f, 'Reintentar')).toBeUndefined();
  });

  it('429 y 503 ofrecen reintento', () => {
    const f = crear(() => throwError(() => new HttpErrorResponse({ status: 429, headers: undefined })));
    expect(boton(f, 'Reintentar')).toBeDefined();
  });

  it('una celda larga recortada con puntos suspensivos se muestra como texto y puede contenerse', () => {
    const larga = 'x'.repeat(3000) + '…';
    const s = new Subject<PaginaCsvPublica>();
    const f = crear(() => s);
    s.next(pagina(1, [[larga, 'ok']]));
    f.detectChanges();
    const td = el(f).querySelector('tbody td') as HTMLElement;
    expect(td.textContent).toBe(larga);
    expect(td.textContent?.endsWith('…')).toBe(true);
    expect(el(f).querySelectorAll('tbody tr').length).toBe(1);
  });

  it('al destruirse cancela la petición en curso', () => {
    const s = new Subject<PaginaCsvPublica>();
    const f = crear(() => s);
    expect(s.observed).toBe(true);
    f.destroy();
    expect(s.observed).toBe(false);
  });
});
