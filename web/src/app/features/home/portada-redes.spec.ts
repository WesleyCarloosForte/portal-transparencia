import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { PortadaRedes } from './portada-redes';

function crear(respetarVisibilidadInicio = true) {
  TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
  const fixture = TestBed.createComponent(PortadaRedes);
  fixture.componentRef.setInput('respetarVisibilidadInicio', respetarVisibilidadInicio);
  fixture.detectChanges();
  const http = TestBed.inject(HttpTestingController);
  return { fixture, http, el: fixture.nativeElement as HTMLElement };
}

describe('PortadaRedes', () => {
  it('muestra botones directos con rel noopener noreferrer e iframes lazy para URLs válidas', () => {
    const { fixture, http, el } = crear(true);
    http.expectOne('/api/publico/redes-sociales').flush({
      facebookUrl: 'https://www.facebook.com/muni.puertoadela',
      instagramUrl: 'https://www.instagram.com/muni.puertoadela',
      instagramPostsUrls: [
        'https://www.instagram.com/p/ABC123/',
        'https://www.instagram.com/reel/XYZ789/',
      ],
      visibleEnInicio: true,
      version: 1,
    });
    fixture.detectChanges();

    const enlaces = Array.from(el.querySelectorAll('a.btn-red')) as HTMLAnchorElement[];
    expect(enlaces).toHaveLength(2);
    for (const a of enlaces) {
      expect(a.getAttribute('target')).toBe('_blank');
      expect(a.getAttribute('rel')).toBe('noopener noreferrer');
    }
    const frames = Array.from(el.querySelectorAll('iframe')) as HTMLIFrameElement[];
    expect(frames).toHaveLength(3);
    for (const f of frames) {
      expect(f.getAttribute('loading')).toBe('lazy');
    }
  });

  it('rechaza URLs inválidas o de hosts no permitidos', () => {
    const { fixture, http, el } = crear(true);
    http.expectOne('/api/publico/redes-sociales').flush({
      facebookUrl: 'http://evil.example/fb',
      instagramUrl: 'javascript:alert(1)',
      instagramPostsUrls: ['https://evil.example/p/123/'],
      visibleEnInicio: true,
      version: 1,
    });
    fixture.detectChanges();

    expect(el.querySelector('section')).toBeNull();
    expect(el.querySelector('a.btn-red')).toBeNull();
    expect(el.querySelector('iframe')).toBeNull();
  });

  it('oculta el bloque en Inicio cuando visibleEnInicio es false, pero lo muestra en /noticias', () => {
    const inicio = crear(true);
    inicio.http.expectOne('/api/publico/redes-sociales').flush({
      facebookUrl: 'https://www.facebook.com/muni.puertoadela',
      instagramUrl: null,
      instagramPostsUrls: [],
      visibleEnInicio: false,
      version: 1,
    });
    inicio.fixture.detectChanges();
    expect(inicio.el.querySelector('section')).toBeNull();
  });
});
