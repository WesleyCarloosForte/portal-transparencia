import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { FichaPublicaPage, tamanoLegible } from './ficha-publica-page';

const ficha = (estado: string) => ({
  id: 'p-1', slugId: 'nomina-1', estado, titulo: 'Nómina de prueba', resumen: 'Resumen inventado', referencia: null, tipoDocumento: null, dependencia: null,
  fechaDocumento: '2026-03-01', tipoPeriodo: 'mensual', anioPeriodo: 2026, numeroPeriodo: 3, version: 2, publicadoEnUtc: '2026-03-02T15:00:00Z', modulos: [{ id: 'm1', slug: 'nominas', nombre: 'Nóminas' }, { id: 'm2', slug: 'rendicion-de-cuentas', nombre: 'Rendición de cuentas' }],
  archivos: [{ archivoId: 'a-1', orden: 1, etiqueta: null, nombre: 'datos.csv', tipoValidado: 'csv', tamanoBytes: 2048, sha256: 'x' }],
  historial: [{ version: 1, publicadoEnUtc: '2026-02-01T12:00:00Z' }, { version: 2, publicadoEnUtc: '2026-03-02T15:00:00Z' }],
});

function crear(slugId: string, desde?: string) {
  TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
  const fixture = TestBed.createComponent(FichaPublicaPage);
  fixture.componentRef.setInput('slugId', slugId);
  if (desde !== undefined) fixture.componentRef.setInput('desde', desde);
  fixture.detectChanges();
  return { fixture, http: TestBed.inject(HttpTestingController) };
}

describe('FichaPublicaPage', () => {
  it('muestra una sola vez el archivo repetido (mismo sha256) y "Publicada" con año de 4 dígitos', () => {
    const { fixture, http } = crear('nomina-1');
    const f = ficha('publicada');
    f.archivos = [f.archivos[0], { ...f.archivos[0], archivoId: 'a-2', orden: 2 }, { ...f.archivos[0], archivoId: 'a-3', orden: 3, sha256: 'y' }];
    http.expectOne('/api/publico/publicaciones/nomina-1').flush(f);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelectorAll('.lista-archivos li').length).toBe(2);
    expect(fixture.nativeElement.textContent).toMatch(/Publicada\s*02\/03\/2026/);
  });

  it('publicada: muestra descarga, fecha sin correr el dia e historial', () => {
    const { fixture, http } = crear('nomina-1');
    http.expectOne('/api/publico/publicaciones/nomina-1').flush(ficha('publicada'));
    fixture.detectChanges();
    const t = fixture.nativeElement.textContent as string;
    expect(t).toContain('01/03/2026');
    expect(t).toContain('marzo de 2026');
    expect(t).toContain('Historial de versiones');
    const enlace = fixture.nativeElement.querySelector('a[download]') as HTMLAnchorElement;
    expect(enlace.getAttribute('href')).toBe('/api/publico/publicaciones/p-1/archivos/a-1/descargar');
  });

  it('cada archivo tiene Ver y Descargar; Ver abre el modal y Cerrar devuelve el foco', async () => {
    const { fixture, http } = crear('nomina-1');
    http.expectOne('/api/publico/publicaciones/nomina-1').flush(ficha('publicada'));
    fixture.detectChanges();
    const ver = Array.from(fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>).find((b) => b.getAttribute('aria-label')?.startsWith('Ver '))!;
    expect(fixture.nativeElement.querySelector('a[download]').getAttribute('aria-label')).toBe('Descargar datos.csv');
    expect(ver.getAttribute('aria-label')).toBe('Ver datos.csv');
    expect(ver.textContent!.trim()).toBe('');
    expect(ver.querySelector('svg')?.getAttribute('aria-hidden')).toBe('true');
    ver.focus();
    ver.click();
    fixture.detectChanges();
    for (let i = 0; i < 50 && !fixture.nativeElement.querySelector('app-lector-csv'); i++) {
      await new Promise((r) => setTimeout(r, 20));
      fixture.detectChanges();
    }
    const dialogo = fixture.nativeElement.querySelector('[role="dialog"]') as HTMLElement;
    expect(dialogo).not.toBeNull();
    expect(dialogo.textContent).toContain('datos.csv');
    http.expectOne((r) => r.url.endsWith('/archivos/a-1/csv') && r.params.get('pagina') === '1' && r.params.get('tamano') === '50').flush({
      archivoId: 'a-1', codificacion: 'utf-8', separador: ',', encabezados: ['A'], filas: [['<b>x</b>']], pagina: 1, tamano: 50, totalFilas: 1, totalPaginas: 1,
    });
    fixture.detectChanges();
    expect(dialogo.querySelector('tbody td')?.textContent).toBe('<b>x</b>');
    expect(dialogo.querySelector('tbody b')).toBeNull();
    (dialogo.querySelector('header button[aria-label="Cerrar"]') as HTMLButtonElement).click();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('[role="dialog"]')).toBeNull();
    expect(document.activeElement).toBe(ver);
  });

  it('retirada: solo aviso, sin descarga ni historial', () => {
    const { fixture, http } = crear('nomina-1');
    http.expectOne('/api/publico/publicaciones/nomina-1').flush(ficha('retirada'));
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('fue retirada');
    expect(fixture.nativeElement.querySelector('a[download]')).toBeNull();
    expect(fixture.nativeElement.textContent).not.toContain('Historial');
  });

  it('404: mensaje de no encontrada', () => {
    const { fixture, http } = crear('nada');
    http.expectOne('/api/publico/publicaciones/nada').flush(null, { status: 404, statusText: 'Not Found' });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('No encontramos esta publicación');
  });

  const enlaces = (el: HTMLElement) => Array.from(el.querySelectorAll('a')).map((a) => [a.textContent!.trim(), a.getAttribute('href')]);

  it('migas y volver según la sección real, sin "Nóminas" fijo', () => {
    const { fixture, http } = crear('nomina-1');
    http.expectOne('/api/publico/publicaciones/nomina-1').flush({ ...ficha('publicada'), modulos: [{ id: 'm2', slug: 'rendicion-de-cuentas', nombre: 'Rendición de cuentas' }] });
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const migas = Array.from(el.querySelectorAll('nav[aria-label="Ubicación"] li')).map((l) => l.textContent!.trim());
    expect(migas).toEqual(['Inicio', 'Transparencia', 'Rendición de cuentas', 'Nómina de prueba']);
    expect(el.querySelector('p.volver a')!.getAttribute('href')).toBe('/transparencia/rendicion-de-cuentas');
    expect(el.querySelector('p.volver')!.textContent).toContain('Volver a Rendición de cuentas');
    expect(el.textContent).not.toContain('Volver a Nóminas');
  });

  it('desde válido: vuelve conservando los filtros', () => {
    const { fixture, http } = crear('nomina-1', '/nominas?anio=2026&mes=3&pagina=2');
    http.expectOne('/api/publico/publicaciones/nomina-1').flush(ficha('publicada'));
    fixture.detectChanges();
    const volver = (fixture.nativeElement as HTMLElement).querySelector('p.volver a')!;
    expect(volver.getAttribute('href')).toBe('/nominas?anio=2026&mes=3&pagina=2');
    expect(volver.textContent).toContain('Volver a Nóminas');
  });

  it.each(['https://malo.example/robo', '//malo.example', '/\\malo.example', 'javascript:alert(1)', '/admin'])('desde no permitido (%s) se ignora', (desde) => {
    const { fixture, http } = crear('nomina-1', desde);
    http.expectOne('/api/publico/publicaciones/nomina-1').flush(ficha('publicada'));
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('p.volver a')!.getAttribute('href')).toBe('/nominas');
    expect(enlaces(el).some(([, h]) => /malo|javascript|admin/.test(h ?? ''))).toBe(false);
  });

  it('muestra las secciones a las que pertenece', () => {
    const { fixture, http } = crear('nomina-1');
    http.expectOne('/api/publico/publicaciones/nomina-1').flush(ficha('publicada'));
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(enlaces(el)).toContainEqual(['Rendición de cuentas', '/transparencia/rendicion-de-cuentas']);
    expect(el.querySelector('dl')!.textContent).toContain('Secciones');
  });

  it('una noticia vuelve a /noticias aunque venga otro desde', () => {
    const { fixture, http } = crear('noticia-1', '/nominas?anio=2026');
    http.expectOne('/api/publico/publicaciones/noticia-1').flush({ ...ficha('publicada'), titulo: 'Una noticia', modulos: [{ id: 'n', slug: 'noticias-y-actividades', nombre: 'Noticias y actividades' }] });
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('p.volver a')!.getAttribute('href')).toBe('/noticias');
    expect(Array.from(el.querySelectorAll('nav[aria-label="Ubicación"] li')).map((l) => l.textContent!.trim())).toEqual(['Inicio', 'Noticias', 'Una noticia']);
  });

  it('retirada conserva migas y vuelta', () => {
    const { fixture, http } = crear('nomina-1', '/nominas');
    http.expectOne('/api/publico/publicaciones/nomina-1').flush(ficha('retirada'));
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).querySelector('p.volver a')!.getAttribute('href')).toBe('/nominas');
  });

  it('tamanoLegible', () => {
    expect(tamanoLegible(500)).toBe('500 bytes');
    expect(tamanoLegible(2048)).toBe('2,0 KB');
  });

  describe('imágenes', () => {
    const img = (n: number, tipo = 'jpeg') => ({ archivoId: `i-${n}`, orden: n, etiqueta: `Foto ${n}`, nombre: `foto-${n}.${tipo}`, tipoValidado: tipo, tamanoBytes: 5000, sha256: `h-${n}` });
    const pdf = { archivoId: 'd-1', orden: 0, etiqueta: null, nombre: 'acta.pdf', tipoValidado: 'pdf', tamanoBytes: 3000, sha256: 'hp' };
    function conArchivos(archivos: unknown[]) {
      const { fixture, http } = crear('nomina-1');
      http.expectOne('/api/publico/publicaciones/nomina-1').flush({ ...ficha('publicada'), archivos });
      fixture.detectChanges();
      return fixture.nativeElement as HTMLElement;
    }

    const galeria = (el: HTMLElement) => el.querySelector('app-galeria-imagenes') as HTMLElement;
    const imgs = (el: HTMLElement) => Array.from(el.querySelectorAll('app-galeria-imagenes .diapositiva img')) as HTMLImageElement[];
    const flecha = (el: HTMLElement, cual: 'ant' | 'sig') => el.querySelector(`app-galeria-imagenes .flecha.${cual}`) as HTMLButtonElement;

    it('solo imágenes: carrusel directo, sin lista, nombres, modal ni descarga; solo la primera se pide al abrir', () => {
      const { fixture, http } = crear('nomina-1');
      http.expectOne('/api/publico/publicaciones/nomina-1').flush({ ...ficha('publicada'), archivos: [img(1), img(2), img(3, 'png')] });
      fixture.detectChanges();
      const el = fixture.nativeElement as HTMLElement;
      const region = galeria(el).querySelector('section')!;
      expect(region.getAttribute('role')).toBe('region');
      expect(region.getAttribute('aria-roledescription')).toBe('carrusel');
      expect(region.getAttribute('aria-label')).toBe('Fotos de Nómina de prueba');
      expect(imgs(el)).toHaveLength(1);
      expect(imgs(el)[0].getAttribute('src')).toBe('/api/publico/publicaciones/p-1/archivos/i-1/descargar?disposicion=inline');
      expect(imgs(el)[0].alt).toBe('Nómina de prueba, imagen 1 de 3');
      expect(imgs(el)[0].getAttribute('loading')).toBe('eager');
      expect(el.querySelector('#t-archivos')).toBeNull();
      expect(el.querySelector('.lista-archivos')).toBeNull();
      expect(el.querySelector('app-visor-documento')).toBeNull();
      expect(el.textContent).not.toContain('foto-1');
      expect(el.textContent).not.toContain('Foto 1');
      expect(el.textContent).not.toContain('Procedencia');
      expect(el.textContent).not.toContain('no tiene archivos');
      expect(galeria(el).querySelector('.contador')!.textContent!.trim()).toBe('1 de 3');
      expect(galeria(el).querySelector('.contador')!.getAttribute('aria-live')).toBe('polite');
    });

    it('al cargar la actual se habilita la siguiente (diferida) y la miniatura solo usa fotos ya cargadas', () => {
      const { fixture, http } = crear('nomina-1');
      http.expectOne('/api/publico/publicaciones/nomina-1').flush({ ...ficha('publicada'), archivos: [img(1), img(2), img(3)] });
      fixture.detectChanges();
      const el = fixture.nativeElement as HTMLElement;
      expect(galeria(el).querySelectorAll('.mini img')).toHaveLength(0);
      imgs(el)[0].dispatchEvent(new Event('load'));
      fixture.detectChanges();
      expect(imgs(el).map((i) => i.getAttribute('loading'))).toEqual(['eager', 'lazy']);
      expect(galeria(el).querySelectorAll('.mini img')).toHaveLength(1);
      expect(imgs(el)).toHaveLength(2);
    });

    it('flechas y extremos: anterior inhabilitada en la primera, siguiente en la última; contador y aria-current', () => {
      const { fixture, http } = crear('nomina-1');
      http.expectOne('/api/publico/publicaciones/nomina-1').flush({ ...ficha('publicada'), archivos: [img(1), img(2), img(3)] });
      fixture.detectChanges();
      const el = fixture.nativeElement as HTMLElement;
      const minis = () => Array.from(galeria(el).querySelectorAll('.mini')) as HTMLButtonElement[];
      expect(flecha(el, 'ant').getAttribute('aria-disabled')).toBe('true');
      expect(flecha(el, 'sig').getAttribute('aria-disabled')).toBe('false');
      expect(minis().map((m) => m.getAttribute('aria-current'))).toEqual(['true', null, null]);
      flecha(el, 'ant').click();
      fixture.detectChanges();
      expect(galeria(el).querySelector('.contador')!.textContent!.trim()).toBe('1 de 3');
      flecha(el, 'sig').click();
      fixture.detectChanges();
      expect(galeria(el).querySelector('.contador')!.textContent!.trim()).toBe('2 de 3');
      expect(flecha(el, 'ant').getAttribute('aria-disabled')).toBe('false');
      minis()[2].click();
      fixture.detectChanges();
      expect(galeria(el).querySelector('.contador')!.textContent!.trim()).toBe('3 de 3');
      expect(minis().map((m) => m.getAttribute('aria-current'))).toEqual([null, null, 'true']);
      expect(flecha(el, 'sig').getAttribute('aria-disabled')).toBe('true');
      flecha(el, 'sig').click();
      fixture.detectChanges();
      expect(galeria(el).querySelector('.contador')!.textContent!.trim()).toBe('3 de 3');
      expect(flecha(el, 'sig').getAttribute('aria-label')).toBe('Imagen siguiente');
      expect(minis()[1].getAttribute('aria-label')).toBe('Ir a la imagen 2 de 3');
    });

    it('teclado: flechas izquierda y derecha en el carrusel; otras teclas no lo atrapan', () => {
      const { fixture, http } = crear('nomina-1');
      http.expectOne('/api/publico/publicaciones/nomina-1').flush({ ...ficha('publicada'), archivos: [img(1), img(2), img(3)] });
      fixture.detectChanges();
      const el = fixture.nativeElement as HTMLElement;
      const pista = galeria(el).querySelector('.pista') as HTMLElement;
      expect(pista.getAttribute('tabindex')).toBe('0');
      const tecla = (key: string) => { const e = new KeyboardEvent('keydown', { key, cancelable: true }); pista.dispatchEvent(e); fixture.detectChanges(); return e; };
      tecla('ArrowRight');
      tecla('ArrowRight');
      expect(galeria(el).querySelector('.contador')!.textContent!.trim()).toBe('3 de 3');
      tecla('ArrowRight');
      expect(galeria(el).querySelector('.contador')!.textContent!.trim()).toBe('3 de 3');
      tecla('ArrowLeft');
      expect(galeria(el).querySelector('.contador')!.textContent!.trim()).toBe('2 de 3');
      expect(tecla('Tab').defaultPrevented).toBe(false);
    });

    it('una sola imagen: sin flechas, contador ni miniaturas; el alt no lleva "N de M"', () => {
      const el = conArchivos([img(1)]);
      expect(imgs(el)[0].alt).toBe('Nómina de prueba, imagen');
      expect(galeria(el).querySelector('.flecha, .contador, .miniaturas, .pista[tabindex]')).toBeNull();
      expect(galeria(el).querySelector('button, a')).toBeNull();
    });

    it('mixta: PDF con Ver y Descargar, y las imágenes aparte', () => {
      const el = conArchivos([pdf, img(1), img(2)]);
      expect(el.querySelectorAll('.lista-archivos li')).toHaveLength(1);
      expect(el.querySelector('.lista-archivos')!.textContent).toContain('acta.pdf');
      expect(el.querySelector('.lista-archivos button[aria-label="Ver acta.pdf"]')).not.toBeNull();
      expect(imgs(el)).toHaveLength(1);
      expect(galeria(el).querySelector('.contador')!.textContent!.trim()).toBe('1 de 2');
      expect(el.textContent).not.toContain('Procedencia');
    });

    it('solo PDF: sin galería', () => {
      const el = conArchivos([pdf]);
      expect(el.querySelector('app-galeria-imagenes')).toBeNull();
      expect(el.querySelectorAll('.lista-archivos li')).toHaveLength(1);
    });

    it('imagen repetida (mismo sha256) se muestra una vez', () => {
      const el = conArchivos([img(1), { ...img(1), archivoId: 'i-9' }]);
      expect(el.querySelectorAll('app-galeria-imagenes img')).toHaveLength(1);
    });

    it('miniaturas de WordPress de la misma foto (sha256 distinto): una sola foto en el carrusel, la original', () => {
      const w = (n: number, nombre: string) => ({ ...img(n), nombre, sha256: `w-${n}` });
      const el = conArchivos([w(1, 'foto-250x175.jpg'), w(2, 'foto-1024x768.jpg'), w(3, 'foto.jpg'), w(4, 'otra-scaled.jpeg'), w(5, 'otra-1024x768.jpeg')]);
      expect(galeria(el).querySelector('.contador')!.textContent!.trim()).toBe('1 de 2');
      expect(imgs(el)[0].getAttribute('src')).toContain('/archivos/i-3/');
    });

    it('si una imagen falla, aviso breve en su lugar y las demás siguen funcionando', () => {
      const { fixture, http } = crear('nomina-1');
      http.expectOne('/api/publico/publicaciones/nomina-1').flush({ ...ficha('publicada'), archivos: [img(1), img(2)] });
      fixture.detectChanges();
      const el = fixture.nativeElement as HTMLElement;
      imgs(el)[0].dispatchEvent(new Event('error'));
      fixture.detectChanges();
      expect(galeria(el).querySelector('.diapositiva [role="status"]')!.textContent).toContain('No se pudo cargar la imagen 1 de 2.');
      expect(imgs(el)).toHaveLength(1);
      flecha(el, 'sig').click();
      fixture.detectChanges();
      expect(imgs(el)).toHaveLength(1);
      expect(imgs(el)[0].alt).toBe('Nómina de prueba, imagen 2 de 2');
      expect(galeria(el).querySelector('.contador')!.textContent!.trim()).toBe('2 de 2');
    });

    describe('videos', () => {
      const vid = (n: number) => ({ archivoId: `v-${n}`, orden: n, etiqueta: null, nombre: `clip-${n}.mp4`, tipoValidado: 'mp4', tamanoBytes: 9000, sha256: `hv-${n}` });
      const videos = (el: HTMLElement) => Array.from(el.querySelectorAll('app-reproductor-videos video')) as HTMLVideoElement[];

      it('un video: reproductor directo sin modal, sin Ver, nombre, tipo ni tamaño; con descarga y sin autoplay', () => {
        const el = conArchivos([vid(1)]);
        const v = videos(el);
        expect(v).toHaveLength(1);
        expect(v[0].hasAttribute('controls')).toBe(true);
        expect(v[0].hasAttribute('playsinline')).toBe(true);
        expect(v[0].getAttribute('preload')).toBe('metadata');
        expect(v[0].autoplay).toBe(false);
        expect(v[0].getAttribute('src')).toBe('/api/publico/publicaciones/p-1/archivos/v-1/descargar?disposicion=inline#t=0.1');
        expect(v[0].getAttribute('aria-label')).toBe('Nómina de prueba, video');
        expect(el.textContent).not.toContain('clip-1');
        expect(el.textContent).not.toContain('MP4');
        expect(el.querySelector('#t-archivos')).toBeNull();
        expect(el.querySelector('.lista-archivos')).toBeNull();
        expect(el.querySelector('button[aria-label^="Ver"]')).toBeNull();
        expect(el.querySelector('app-visor-documento')).toBeNull();
        const d = el.querySelector('app-reproductor-videos a.descarga') as HTMLAnchorElement;
        expect(d.textContent!.trim()).toBe('Descargar video');
        expect(d.getAttribute('href')).toContain('/archivos/v-1/descargar');
      });

      it('varios videos llevan "video N de M"; orden: otros archivos, videos y fotos', () => {
        const el = conArchivos([img(1), vid(1), vid(2), pdf]);
        expect(videos(el).map((v) => v.getAttribute('aria-label'))).toEqual(['Nómina de prueba, video 1 de 2', 'Nómina de prueba, video 2 de 2']);
        const orden = ['.lista-archivos', 'app-reproductor-videos', 'app-galeria-imagenes'].map((q) => Array.from(el.querySelectorAll('main *')).indexOf(el.querySelector(q)!));
        expect(orden[0]).toBeGreaterThanOrEqual(0);
        expect(orden).toEqual([...orden].sort((a, b) => a - b));
        expect(el.querySelectorAll('.lista-archivos li')).toHaveLength(1);
        expect(el.querySelector('.lista-archivos')!.textContent).not.toContain('clip');
      });

      it('si un video falla: aviso breve y la descarga sigue disponible; los demás siguen', () => {
        const { fixture, http } = crear('nomina-1');
        http.expectOne('/api/publico/publicaciones/nomina-1').flush({ ...ficha('publicada'), archivos: [vid(1), vid(2)] });
        fixture.detectChanges();
        const el = fixture.nativeElement as HTMLElement;
        videos(el)[0].dispatchEvent(new Event('error'));
        fixture.detectChanges();
        expect(el.querySelector('app-reproductor-videos [role="status"]')!.textContent).toContain('No se pudo cargar el video 1 de 2.');
        expect(videos(el)).toHaveLength(1);
        expect(el.querySelectorAll('app-reproductor-videos a.descarga')).toHaveLength(2);
      });

      it('al destruir la página se detienen y sueltan los videos', () => {
        const { fixture, http } = crear('nomina-1');
        http.expectOne('/api/publico/publicaciones/nomina-1').flush({ ...ficha('publicada'), archivos: [vid(1)] });
        fixture.detectChanges();
        const v = videos(fixture.nativeElement)[0];
        v.pause = vi.fn();
        v.load = vi.fn();
        fixture.destroy();
        expect(v.pause).toHaveBeenCalled();
        expect(v.hasAttribute('src')).toBe(false);
      });
    });
  });

  it('regresión: una respuesta vieja no pisa la de la ficha nueva (orden inverso)', () => {
    const { fixture, http } = crear('nomina-1');
    const vieja = http.expectOne('/api/publico/publicaciones/nomina-1');
    fixture.componentRef.setInput('slugId', 'nomina-2');
    fixture.detectChanges();
    const nueva = http.expectOne('/api/publico/publicaciones/nomina-2');
    nueva.flush({ ...ficha('publicada'), id: 'p-2', slugId: 'nomina-2', titulo: 'Ficha nueva' });
    vieja.flush({ ...ficha('publicada'), titulo: 'Ficha vieja' });
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Ficha nueva');
    expect(fixture.nativeElement.textContent).not.toContain('Ficha vieja');
  });
});
