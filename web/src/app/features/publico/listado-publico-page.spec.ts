import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, TestRequest, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { ListadoPublicoPage } from './listado-publico-page';

const mod = (id: string, parentId: string | null, orden: number, nombre: string, total: number, descripcion: string | null = null) =>
  ({ id, parentId, slug: id, nombre, descripcion, orden, totalPublicaciones: total });
const MODULOS = [
  mod('leyes', null, 1, 'Leyes', 5),
  mod('ley-a', 'leyes', 1, 'Ley A', 3, 'Descripción A'),
  mod('nominas', 'leyes', 2, 'Nóminas', 2),
  mod('ley-vacia', 'leyes', 3, 'Vacía', 0),
  mod('suelto', null, 2, 'Suelto', 1),
  mod('noticias-y-actividades', null, 3, 'Noticias', 9),
];
const vacio = { items: [], total: 0, pagina: 1, tamano: 20 };
const opciones = {
  anios: [{ valor: 2026, total: 3 }, { valor: 2025, total: 1 }],
  meses: [{ valor: 9, total: 2 }],
  tipos: [{ valor: 'nomina', total: 4 }],
  secciones: [{ slug: 'nominas', nombre: 'Nóminas', total: 4 }],
};

describe('ListadoPublicoPage', () => {
  function crear() {
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    const router = TestBed.inject(Router);
    vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const fixture = TestBed.createComponent(ListadoPublicoPage);
    const http = TestBed.inject(HttpTestingController);
    const lista = (): TestRequest => http.expectOne((x) => x.url === '/api/publico/publicaciones');
    const filtros = (): TestRequest => http.expectOne((x) => x.url === '/api/publico/publicaciones/filtros');
    return { fixture, router, http, lista, filtros, el: fixture.nativeElement as HTMLElement };
  }

  it('sección fija: carga con los filtros de la URL y no excluye nada', () => {
    const { fixture, lista, filtros, el } = crear();
    fixture.componentRef.setInput('slug', 'nominas');
    fixture.componentRef.setInput('titulo', 'Nóminas');
    fixture.componentRef.setInput('q', 'sueldos');
    fixture.componentRef.setInput('anio', '2026');
    fixture.componentRef.setInput('mes', '9');
    fixture.componentRef.setInput('tipo', 'nomina');
    fixture.componentRef.setInput('pagina', '2');
    fixture.detectChanges();
    const r = lista();
    expect(r.request.params.get('moduloSlug')).toBe('nominas');
    expect(r.request.params.get('excluirModuloSlug')).toBeNull();
    expect(r.request.params.get('q')).toBe('sueldos');
    expect(r.request.params.get('anioPeriodo')).toBe('2026');
    expect(r.request.params.get('mes')).toBe('9');
    expect(r.request.params.get('tipoDocumento')).toBe('nomina');
    expect(r.request.params.get('pagina')).toBe('2');
    r.flush({ ...vacio, pagina: 2 });
    filtros().flush(opciones);
    fixture.detectChanges();
    expect(el.textContent).toContain('No hay publicaciones que coincidan');
    expect(el.querySelector('#f-seccion')).toBeNull();
  });

  it('regresión: /transparencia/:slug sin título de ruta usa el nombre de la sección en el h1', () => {
    const { fixture, http, lista, filtros, el } = crear();
    fixture.componentRef.setInput('slug', 'fonacide');
    // El router entrega undefined cuando la ruta no define data.titulo.
    fixture.componentRef.setInput('titulo', undefined);
    fixture.detectChanges();
    http.expectOne('/api/publico/modulos/fonacide').flush({ id: '1', parentId: null, slug: 'fonacide', nombre: 'FONACIDE', descripcion: null, orden: 4 });
    lista().flush(vacio);
    filtros().flush(opciones);
    fixture.detectChanges();
    expect(el.querySelector('h1')?.textContent?.trim()).toBe('FONACIDE');
  });

  it('índice sin sección: deja fuera las noticias en el listado y en las opciones', () => {
    const { fixture, http, el } = crear();
    fixture.detectChanges();
    http.match('/api/publico/modulos').forEach((m) => m.flush(MODULOS));
    const lista = http.expectOne((x) => x.url === '/api/publico/publicaciones');
    const filtros = http.expectOne((x) => x.url === '/api/publico/publicaciones/filtros');
    expect(lista.request.params.get('excluirModuloSlug')).toBe('noticias-y-actividades');
    expect(lista.request.params.get('moduloSlug')).toBeNull();
    expect(filtros.request.params.get('excluirModuloSlug')).toBe('noticias-y-actividades');
    lista.flush(vacio);
    filtros.flush(opciones);
    fixture.detectChanges();
    expect(el.querySelector('#f-seccion')).not.toBeNull();
    // Categorías agrupadas: un grupo con sus hijas (nombre, descripción y cantidad) y las raíces sin hijos aparte; sin noticias ni vacías.
    const grupos = Array.from(el.querySelectorAll('nav.grupos .grupo'));
    expect(grupos.map((g) => g.querySelector('h2')?.textContent?.replace(/\s+/g, ' ').trim())).toEqual(['Leyes', 'Otras secciones']);
    const hijas = Array.from(grupos[0].querySelectorAll('ul a'));
    expect(hijas.map((a) => a.getAttribute('href'))).toEqual(['/transparencia/ley-a', '/nominas']);
    expect(hijas[0].textContent).toContain('Ley A');
    expect(hijas[0].querySelector('.cuenta')!.getAttribute('aria-label')).toBe('3 documentos');
    expect(el.textContent).not.toContain('Vacía');
    expect(el.textContent).not.toContain('Noticias');
  });

  it('categoría: volver al grupo, hermanas con la actual marcada y accesos por año y tipo', () => {
    const { fixture, http, router, lista, filtros, el } = crear();
    fixture.componentRef.setInput('slug', 'ley-a');
    fixture.detectChanges();
    http.expectOne('/api/publico/modulos/ley-a').flush(MODULOS[1]);
    http.match('/api/publico/modulos').forEach((m) => m.flush(MODULOS));
    lista().flush(vacio);
    filtros().flush(opciones);
    fixture.detectChanges();
    expect(el.querySelector('a.volver')?.getAttribute('href')).toBe('/transparencia/leyes');
    expect(el.querySelector('a.volver')?.textContent?.trim()).toBe('Leyes');
    const hermanas = Array.from(el.querySelectorAll('app-categorias-relacionadas a'));
    expect(hermanas.map((a) => a.getAttribute('href'))).toEqual(['/transparencia/ley-a', '/nominas']);
    expect(hermanas.map((a) => a.getAttribute('aria-current'))).toEqual(['page', null]);
    // Un solo control por filtro: botones de acceso, sin las listas Año y Tipo.
    expect(el.querySelector('#f-anio')).toBeNull();
    expect(el.querySelector('#f-tipo')).toBeNull();
    const anios = Array.from(el.querySelectorAll('[aria-label="Año"] button')).map((b) => b.textContent?.trim());
    expect(anios).toEqual(['Todos', '2026 (3)', '2025 (1)']);
    const tipos = Array.from(el.querySelectorAll('[aria-labelledby="g-tipo"] button')).map((b) => b.textContent?.trim());
    expect(tipos[0]).toBe('Todos');
    ((el.querySelectorAll('[aria-label="Año"] button')[2]) as HTMLButtonElement).click();
    expect(router.navigate).toHaveBeenCalledWith([], { queryParams: { q: null, anio: 2025, mes: null, seccion: null, tipo: null, pagina: null }, queryParamsHandling: 'merge' });
  });

  it('grupo: enlaza a sus categorías con documentos', () => {
    const { fixture, http, lista, filtros, el } = crear();
    fixture.componentRef.setInput('slug', 'leyes');
    fixture.detectChanges();
    http.expectOne('/api/publico/modulos/leyes').flush(MODULOS[0]);
    http.match('/api/publico/modulos').forEach((m) => m.flush(MODULOS));
    lista().flush(vacio);
    filtros().flush(opciones);
    fixture.detectChanges();
    const hijas = Array.from(el.querySelectorAll('app-categorias-relacionadas a')).map((a) => a.getAttribute('href'));
    expect(hijas).toEqual(['/transparencia/ley-a', '/nominas']);
  });

  it('si la API de módulos falla, la página sigue con el volver a Transparencia', () => {
    const { fixture, http, lista, filtros, el } = crear();
    fixture.componentRef.setInput('slug', 'ley-a');
    fixture.componentRef.setInput('titulo', 'Ley A');
    fixture.detectChanges();
    http.match('/api/publico/modulos').forEach((m) => m.flush('x', { status: 500, statusText: 'Error' }));
    lista().flush(vacio);
    filtros().flush(opciones);
    fixture.detectChanges();
    expect(el.querySelector('a.volver')?.getAttribute('href')).toBe('/transparencia');
    expect(el.querySelector('app-categorias-relacionadas a')).toBeNull();
  });

  it('índice con sección elegida: consulta esa sección y no excluye', () => {
    const { fixture, http, lista, filtros } = crear();
    fixture.componentRef.setInput('seccion', 'noticias-y-actividades');
    fixture.detectChanges();
    http.match('/api/publico/modulos').forEach((m) => m.flush([]));
    const r = lista();
    expect(r.request.params.get('moduloSlug')).toBe('noticias-y-actividades');
    expect(r.request.params.get('excluirModuloSlug')).toBeNull();
    expect(filtros().request.params.get('excluirModuloSlug')).toBeNull();
  });

  it('buscar actualiza la URL y vuelve a la página 1', async () => {
    const { fixture, router, lista, filtros, el } = crear();
    fixture.componentRef.setInput('slug', 'nominas');
    fixture.componentRef.setInput('titulo', 'Nóminas');
    fixture.componentRef.setInput('pagina', '3');
    fixture.detectChanges();
    lista().flush({ ...vacio, pagina: 3 });
    filtros().flush(opciones);
    fixture.detectChanges();
    await fixture.whenStable();
    const q = el.querySelector('#f-q') as HTMLInputElement;
    q.value = 'enero';
    q.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    (el.querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
    expect(router.navigate).toHaveBeenCalledWith([], { queryParams: { q: 'enero', anio: null, mes: null, seccion: null, tipo: null, pagina: null }, queryParamsHandling: 'merge' });
  });

  it('elegir un año se aplica al instante y vuelve a la página 1', () => {
    const { fixture, router, lista, filtros, el } = crear();
    fixture.componentRef.setInput('slug', 'nominas');
    fixture.componentRef.setInput('pagina', '4');
    fixture.detectChanges();
    lista().flush({ ...vacio, pagina: 4 });
    filtros().flush(opciones);
    fixture.detectChanges();
    const botones = Array.from(el.querySelectorAll('[aria-label="Año"] button')) as HTMLButtonElement[];
    expect(botones.map((b) => b.textContent?.trim())).toEqual(['Todos', '2026 (3)', '2025 (1)']);
    botones[2].click();
    expect(router.navigate).toHaveBeenCalledWith([], { queryParams: { q: null, anio: 2025, mes: null, seccion: null, tipo: null, pagina: null }, queryParamsHandling: 'merge' });
  });

  it('Limpiar filtros quita todo de la URL', () => {
    const { fixture, router, lista, filtros, el } = crear();
    fixture.componentRef.setInput('slug', 'nominas');
    fixture.componentRef.setInput('anio', '2026');
    fixture.componentRef.setInput('tipo', 'nomina');
    fixture.componentRef.setInput('pagina', '2');
    fixture.detectChanges();
    lista().flush({ ...vacio, pagina: 2 });
    filtros().flush(opciones);
    fixture.detectChanges();
    const boton = Array.from(el.querySelectorAll('button')).find((b) => b.textContent?.trim() === 'Limpiar filtros') as HTMLButtonElement;
    expect(boton.disabled).toBe(false);
    boton.click();
    expect(router.navigate).toHaveBeenCalledWith([], { queryParams: { q: null, anio: null, mes: null, seccion: null, tipo: null, pagina: null }, queryParamsHandling: 'merge' });
  });

  it('un valor sin resultados sigue visible como elegido con (0) y el total en cero', () => {
    const { fixture, lista, filtros, el } = crear();
    fixture.componentRef.setInput('slug', 'nominas');
    fixture.componentRef.setInput('anio', '1999');
    fixture.detectChanges();
    lista().flush(vacio);
    filtros().flush(opciones);
    fixture.detectChanges();
    const botones = Array.from(el.querySelectorAll('[aria-label="Año"] button')) as HTMLButtonElement[];
    expect(botones.map((b) => b.textContent?.trim())).toContain('1999 (0)');
    expect(botones.find((b) => b.textContent?.includes('1999'))?.getAttribute('aria-pressed')).toBe('true');
    expect(el.textContent).toContain('0 documentos');
    expect(el.textContent).toContain('Quitar los filtros');
  });

  it('error al cargar: mensaje claro (429) y reintento', () => {
    const { fixture, http, lista, filtros, el } = crear();
    fixture.componentRef.setInput('slug', 'nominas');
    fixture.detectChanges();
    lista().flush(null, { status: 429, statusText: 'Too Many Requests' });
    filtros().flush(opciones);
    fixture.detectChanges();
    expect(el.textContent).toContain('Demasiados');
    (Array.from(el.querySelectorAll('button')).find((b) => b.textContent?.trim() === 'Reintentar') as HTMLButtonElement).click();
    http.expectOne((x) => x.url === '/api/publico/publicaciones').flush(vacio);
  });

  it('los enlaces de la lista llevan "desde" con la ruta y los filtros', () => {
    const { fixture, lista, filtros, el } = crear();
    fixture.componentRef.setInput('slug', 'nominas');
    fixture.componentRef.setInput('anio', '2026');
    fixture.componentRef.setInput('pagina', '2');
    fixture.detectChanges();
    lista().flush({
      items: [{ id: 'p', slugId: 'p-1', titulo: 'Nómina', resumen: null, tipoDocumento: null, dependencia: null, fechaDocumento: null, tipoPeriodo: 'mensual', anioPeriodo: 2026, numeroPeriodo: 9, version: 1, publicadoEnUtc: '2026-01-01T00:00:00Z', modulos: [], archivos: [] }],
      total: 21, pagina: 2, tamano: 20,
    });
    filtros().flush(opciones);
    fixture.detectChanges();
    const a = el.querySelector('a.titulo') as HTMLAnchorElement;
    expect(a.getAttribute('href')).toBe('/publicaciones/p-1?desde=%2Fnominas%3Fanio%3D2026%26pagina%3D2');
  });

  it('regresión: respuestas viejas (lista, módulo y opciones) no pisan a las nuevas, en orden inverso', () => {
    const { fixture, http } = crear();
    fixture.componentRef.setInput('slug', 'ley-a');
    fixture.componentRef.setInput('titulo', undefined);
    fixture.detectChanges();
    const modViejo = http.expectOne('/api/publico/modulos/ley-a');
    const listaVieja = http.expectOne((x) => x.url === '/api/publico/publicaciones');
    const filtrosViejo = http.expectOne((x) => x.url === '/api/publico/publicaciones/filtros');
    fixture.componentRef.setInput('slug', 'nominas');
    fixture.detectChanges();
    const modNuevo = http.expectOne('/api/publico/modulos/nominas');
    const listaNueva = http.expectOne((x) => x.url === '/api/publico/publicaciones');
    const filtrosNuevo = http.expectOne((x) => x.url === '/api/publico/publicaciones/filtros');
    const item = (titulo: string) => ({ id: titulo, slugId: titulo, titulo, resumen: null, tipoDocumento: null, fechaDocumento: null, tipoPeriodo: null, anioPeriodo: null, numeroPeriodo: null, publicadoEnUtc: '2026-03-02T15:00:00Z', modulos: [], archivos: [] });
    modNuevo.flush({ id: 'n', parentId: null, slug: 'nominas', nombre: 'Módulo nuevo', descripcion: null, orden: 1 });
    listaNueva.flush({ items: [item('Doc nuevo')], total: 1, pagina: 1, tamano: 20 });
    filtrosNuevo.flush(opciones);
    modViejo.flush({ id: 'v', parentId: null, slug: 'ley-a', nombre: 'Módulo viejo', descripcion: null, orden: 1 });
    listaVieja.flush({ items: [item('Doc viejo')], total: 1, pagina: 1, tamano: 20 });
    filtrosViejo.flush({ anios: [{ valor: 1999, total: 1 }], meses: [], tipos: [], secciones: [] });
    fixture.detectChanges();
    const t = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(t).toContain('Módulo nuevo');
    expect(t).not.toContain('Módulo viejo');
    expect(t).toContain('Doc nuevo');
    expect(t).not.toContain('Doc viejo');
    expect(t).not.toContain('1999');
  });

  describe('agrupación por letras de ley', () => {
    it('muestra secciones con documentos en orden, duplica fichas con 2 letras, agrupa sin letra en Otros y pliega incisos vacíos', () => {
      const { fixture, http } = crear();
      fixture.componentRef.setInput('slug', 'ley-5189-2014');
      fixture.componentRef.setInput('titulo', undefined);
      fixture.detectChanges();

      http.expectOne('/api/publico/modulos/ley-5189-2014').flush({
        id: 'm-5189', parentId: null, slug: 'ley-5189-2014', nombre: 'Ley 5189/2014', descripcion: null, orden: 1,
        letras: [
          { id: 'l-a', letra: 'A', titulo: 'Estructura orgánica.', orden: 1, totalPublicaciones: 0 },
          { id: 'l-c', letra: 'C', titulo: 'Nómina completa de funcionarios.', orden: 3, totalPublicaciones: 1 },
          { id: 'l-g', letra: 'G', titulo: 'Comisionados a otras instituciones.', orden: 7, totalPublicaciones: 1 },
          { id: 'l-h', letra: 'H', titulo: 'Comisionados desde otras instituciones.', orden: 8, totalPublicaciones: 1 },
        ],
      });

      const pub = (id: string, titulo: string, letras: { moduloSlug: string; letra: string; titulo: string }[]) => ({
        id, slugId: id, titulo, resumen: null, tipoDocumento: null, fechaDocumento: null,
        tipoPeriodo: null, anioPeriodo: 2025, numeroPeriodo: null,
        publicadoEnUtc: '2026-03-02T15:00:00Z', modulos: [], archivos: [], letras,
      });

      http.match((x) => x.url === '/api/publico/publicaciones').forEach((r) => r.flush(vacio));
      http.expectOne((x) => x.url === '/api/publico/publicaciones/filtros').flush(opciones);
      fixture.detectChanges();

      http.expectOne((x) => x.url === '/api/publico/publicaciones' && x.params.get('tamano') === '200').flush({
        items: [
          pub('p-c', 'Nómina Enero', [{ moduloSlug: 'ley-5189-2014', letra: 'C', titulo: 'Nómina completa de funcionarios.' }]),
          pub('p-gh', 'Comisionados Dual', [
            { moduloSlug: 'ley-5189-2014', letra: 'G', titulo: 'Comisionados a otras instituciones.' },
            { moduloSlug: 'ley-5189-2014', letra: 'H', titulo: 'Comisionados desde otras instituciones.' },
          ]),
          pub('p-art7', 'Resumen Art. 7', []),
        ],
        total: 3, pagina: 1, tamano: 200,
      });
      fixture.detectChanges();

      const el = fixture.nativeElement as HTMLElement;
      const secciones = Array.from(el.querySelectorAll('.seccion-letra'));
      expect(secciones).toHaveLength(4); // C, G, H + Otros documentos de la ley
      expect(secciones[0].querySelector('.inciso-tag')!.textContent!.trim()).toBe('Inciso C');
      expect(secciones[0].textContent).toContain('Nómina Enero');
      expect(secciones[1].querySelector('.inciso-tag')!.textContent!.trim()).toBe('Inciso G');
      expect(secciones[1].textContent).toContain('Comisionados Dual');
      expect(secciones[2].querySelector('.inciso-tag')!.textContent!.trim()).toBe('Inciso H');
      expect(secciones[2].textContent).toContain('Comisionados Dual');
      expect(secciones[3].textContent).toContain('Otros documentos de la ley');
      expect(secciones[3].textContent).toContain('Resumen Art. 7');

      const vacios = el.querySelector('details.incisos-vacios') as HTMLDetailsElement;
      expect(vacios).not.toBeNull();
      expect(vacios.open).toBe(false);
      expect(vacios.textContent).toContain('Inciso A');
      expect(vacios.textContent).toContain('Estructura orgánica.');
    });
  });
});
