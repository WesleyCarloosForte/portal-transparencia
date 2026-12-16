import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { FichaPublicaPage, tamanoLegible } from './ficha-publica-page';

const ficha = (estado: string) => ({
  id: 'p-1', slugId: 'nomina-1', estado, titulo: 'Nómina de prueba', resumen: 'Resumen inventado', referencia: null, procedencia: null, tipoDocumento: null, dependencia: null,
  fechaDocumento: '2026-03-01', tipoPeriodo: 'mensual', anioPeriodo: 2026, numeroPeriodo: 3, version: 2, publicadoEnUtc: '2026-03-02T15:00:00Z', modulos: [],
  archivos: [{ archivoId: 'a-1', orden: 1, etiqueta: null, nombre: 'datos.csv', tipoValidado: 'csv', tamanoBytes: 2048, sha256: 'x' }],
  historial: [{ version: 1, publicadoEnUtc: '2026-02-01T12:00:00Z' }, { version: 2, publicadoEnUtc: '2026-03-02T15:00:00Z' }],
});

function crear(slugId: string) {
  TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
  const fixture = TestBed.createComponent(FichaPublicaPage);
  fixture.componentRef.setInput('slugId', slugId);
  fixture.detectChanges();
  return { fixture, http: TestBed.inject(HttpTestingController) };
}

describe('FichaPublicaPage', () => {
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

  it('tamanoLegible', () => {
    expect(tamanoLegible(500)).toBe('500 bytes');
    expect(tamanoLegible(2048)).toBe('2,0 KB');
  });
});
