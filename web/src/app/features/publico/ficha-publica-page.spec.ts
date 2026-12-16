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
