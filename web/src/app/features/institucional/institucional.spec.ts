import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { ContenidoPublico } from '../../shared/models/contenido-publico';
import { PortadaAutoridades } from '../home/portada-autoridades';
import { PortadaServicios } from '../home/portada-servicios';
import { AutoridadesPage } from './autoridades-page';
import { CiudadPage } from './ciudad-page';
import { ContactoPage } from './contacto-page';
import { ServiciosPage } from './servicios-page';

const c = (clave: string, grupo: string, titulo: string, o: Partial<ContenidoPublico> = {}): ContenidoPublico => ({
  clave, grupo, categoria: null, titulo, texto: '', enlace: null, pendienteConfirmacion: false, orden: 1, ...o,
});

function crear<T>(tipo: Type<T>, inputs: Record<string, string> = {}) {
  TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
  const fixture = TestBed.createComponent(tipo);
  for (const [k, v] of Object.entries(inputs)) fixture.componentRef.setInput(k, v);
  fixture.detectChanges();
  const http = TestBed.inject(HttpTestingController);
  return { fixture, http, el: fixture.nativeElement as HTMLElement, pedir: (g: string) => http.expectOne((r) => r.url === '/api/publico/contenidos' && r.params.get('grupo') === g) };
}

const SERVICIOS = [
  c('s1', 'servicio', 'Impuesto inmobiliario', { categoria: 'Tributos', texto: 'Texto <b>1</b>', pendienteConfirmacion: true, orden: 1 }),
  c('s2', 'servicio', 'Licencia', { categoria: 'Tránsito', pendienteConfirmacion: true, orden: 2 }),
  c('s3', 'servicio', 'Documentos municipales', { categoria: 'Ciudadanía', enlace: '/transparencia', orden: 3 }),
  c('s4', 'servicio', 'Malo', { categoria: 'Ciudadanía', enlace: 'javascript:alert(1)', orden: 4 }),
];

describe('ServiciosPage', () => {
  it('categorías sacadas de los datos, aviso una sola vez (sin repetir por ítem) y texto plano', () => {
    const { fixture, pedir, el } = crear(ServiciosPage);
    pedir('servicio').flush(SERVICIOS);
    fixture.detectChanges();
    const botones = Array.from(el.querySelectorAll('.categorias button')).map((b) => b.textContent?.trim());
    expect(botones).toEqual(['Todas', 'Ciudadanía', 'Tránsito', 'Tributos']);
    expect(el.querySelectorAll('.aviso').length).toBe(1);
    expect(el.querySelectorAll('.marca').length).toBe(0);
    expect(el.querySelectorAll('article').length).toBe(4);
    expect(el.querySelector('article b')).toBeNull();
    expect(el.textContent).toContain('Texto <b>1</b>');
    expect(el.querySelector('a.acceso')?.getAttribute('href')).toBe('/transparencia');
    expect(el.querySelectorAll('a.acceso').length).toBe(1);
  });

  it('filtra por la categoría de la URL y la ignora si no existe', () => {
    const a = crear(ServiciosPage, { categoria: 'Tránsito' });
    a.pedir('servicio').flush(SERVICIOS);
    a.fixture.detectChanges();
    expect(a.el.querySelectorAll('article').length).toBe(1);
    TestBed.resetTestingModule();
    const b = crear(ServiciosPage, { categoria: 'Inventada' });
    b.pedir('servicio').flush(SERVICIOS);
    b.fixture.detectChanges();
    expect(b.el.querySelectorAll('article').length).toBe(4);
  });

  it('al elegir una categoría actualiza la URL', () => {
    const { fixture, pedir, el } = crear(ServiciosPage);
    const router = TestBed.inject(Router);
    const nav = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    pedir('servicio').flush(SERVICIOS);
    fixture.detectChanges();
    (el.querySelectorAll('.categorias button')[3] as HTMLButtonElement).click();
    expect(nav).toHaveBeenCalledWith([], { queryParams: { categoria: 'Tributos' }, queryParamsHandling: 'merge' });
  });

  it('error con reintento y vacío con mensaje', () => {
    const { fixture, pedir, el } = crear(ServiciosPage);
    pedir('servicio').flush(null, { status: 500, statusText: 'x' });
    fixture.detectChanges();
    expect(el.querySelector('[role="alert"]')).not.toBeNull();
    (el.querySelector('button.btn') as HTMLButtonElement).click();
    pedir('servicio').flush([]);
    fixture.detectChanges();
    expect(el.textContent).toContain('Todavía no hay servicios publicados.');
  });
});

describe('AutoridadesPage', () => {
  it('muestra Intendencia y Junta con "Pendiente de confirmación municipal", sin fotos', () => {
    const { fixture, pedir, el } = crear(AutoridadesPage);
    pedir('autoridad').flush([
      c('a1', 'autoridad', 'Intendencia Municipal', { texto: 'Órgano ejecutivo', pendienteConfirmacion: true }),
      c('a2', 'autoridad', 'Junta Municipal', { texto: 'Órgano deliberativo', pendienteConfirmacion: true, orden: 2 }),
    ]);
    fixture.detectChanges();
    expect(el.querySelectorAll('article').length).toBe(2);
    expect(el.textContent!.match(/Pendiente de confirmación municipal/g)?.length).toBe(2);
    expect(el.querySelector('img')).toBeNull();
  });
});

describe('CiudadPage', () => {
  it('muestra fotos locales y los datos de la base', () => {
    const { fixture, pedir, el } = crear(CiudadPage);
    pedir('ciudad').flush([c('x', 'ciudad', 'Puerto Adela', { texto: 'Departamento de Canindeyú' })]);
    fixture.detectChanges();
    expect(Array.from(el.querySelectorAll('img')).every((i) => i.getAttribute('src')!.startsWith('/imagenes/'))).toBe(true);
    expect(el.textContent).toContain('Departamento de Canindeyú');
  });
});

describe('ContactoPage', () => {
  it('vacíos dicen Pendiente; sin enlaces ni mapa', () => {
    const { fixture, pedir, el } = crear(ContactoPage);
    pedir('contacto').flush(['direccion', 'correo', 'telefono', 'horario'].map((k, i) => c(`contacto-${k}`, 'contacto', k, { pendienteConfirmacion: true, orden: i })));
    fixture.detectChanges();
    expect(el.querySelectorAll('dd.pendiente').length).toBe(4);
    expect(el.querySelector('a[href^="mailto:"]')).toBeNull();
    expect(el.querySelector('a[href^="tel:"]')).toBeNull();
    expect(el.querySelector('a.mapa')).toBeNull();
    expect(el.querySelector('a[href="https://informacionpublica.paraguay.gov.py/"]')).not.toBeNull();
    expect(el.querySelector('form')).toBeNull();
  });

  it('con valores válidos crea mailto, tel y mapa; con inválidos, texto plano', () => {
    const { fixture, pedir, el } = crear(ContactoPage);
    pedir('contacto').flush([
      c('contacto-direccion', 'contacto', 'Dirección', { texto: 'Calle 1 <i>x</i>' }),
      c('contacto-correo', 'contacto', 'Correo', { texto: 'mesa@ejemplo.gov.py' }),
      c('contacto-telefono', 'contacto', 'Teléfono', { texto: 'pronto' }),
      c('contacto-horario', 'contacto', 'Horario', { texto: 'Lunes a viernes' }),
    ]);
    fixture.detectChanges();
    expect(el.querySelector('a[href="mailto:mesa@ejemplo.gov.py"]')).not.toBeNull();
    expect(el.querySelector('a[href^="tel:"]')).toBeNull();
    expect(el.querySelector('a.mapa')?.getAttribute('href')).toContain('openstreetmap.org/search?query=Calle%201');
    expect(el.textContent).toContain('Calle 1 <i>x</i>');
    expect(el.querySelector('dd i')).toBeNull();
  });
});

describe('bloques de portada', () => {
  it('servicios: máximo 6 y falla por separado', () => {
    const { fixture, pedir, el } = crear(PortadaServicios);
    pedir('servicio').flush(Array.from({ length: 8 }, (_, i) => c(`s${i}`, 'servicio', `Servicio ${i}`, { orden: i })));
    fixture.detectChanges();
    expect(el.querySelectorAll('li').length).toBe(6);
    expect(el.querySelector('a[href="/servicios"]')).not.toBeNull();
  });

  it('autoridades: error propio con reintento', () => {
    const { fixture, pedir, el } = crear(PortadaAutoridades);
    pedir('autoridad').flush(null, { status: 500, statusText: 'x' });
    fixture.detectChanges();
    expect(el.querySelector('[role="alert"]')).not.toBeNull();
  });
});
