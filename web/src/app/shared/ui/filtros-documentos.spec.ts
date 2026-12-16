import { TestBed } from '@angular/core/testing';
import { FiltrosPublicos } from '../models/filtros-publicos';
import { ValoresFiltrosDocumentos } from '../models/valores-filtros-documentos';
import { FiltrosDocumentos } from './filtros-documentos';

const vacios: ValoresFiltrosDocumentos = { q: '', anio: '', mes: '', seccion: '', tipo: '' };
const opciones: FiltrosPublicos = {
  anios: [{ valor: 2026, total: 3 }],
  meses: [{ valor: 9, total: 2 }],
  tipos: [{ valor: 'nomina', total: 4 }],
  secciones: [{ slug: 'nominas', nombre: 'Nóminas', total: 4 }],
};

function crear(valores = vacios, mostrarSeccion = true) {
  const fixture = TestBed.createComponent(FiltrosDocumentos);
  fixture.componentRef.setInput('valores', valores);
  fixture.componentRef.setInput('opciones', opciones);
  fixture.componentRef.setInput('mostrarSeccion', mostrarSeccion);
  fixture.componentRef.setInput('total', 5);
  const emitidos: ValoresFiltrosDocumentos[] = [];
  fixture.componentInstance.cambiar.subscribe((v) => emitidos.push(v));
  const limpiar = vi.fn();
  fixture.componentInstance.limpiar.subscribe(limpiar);
  fixture.detectChanges();
  return { fixture, el: fixture.nativeElement as HTMLElement, emitidos, limpiar };
}

describe('FiltrosDocumentos', () => {
  it('muestra solo opciones con documentos, mes en palabras y contador', () => {
    const { el } = crear();
    const textos = (id: string) => Array.from((el.querySelector(id) as HTMLSelectElement).options).map((o) => o.text);
    expect(textos('#f-mes')).toEqual(['Todos los meses', 'Setiembre (2)']);
    expect(textos('#f-tipo')).toEqual(['Todos los tipos', 'Nómina (4)']);
    expect(textos('#f-seccion')).toEqual(['Todas las secciones', 'Nóminas (4)']);
    expect(el.querySelector('[role="status"]')!.textContent).toContain('5 documentos');
  });

  it('no hay campo de número de período y la sección se oculta en secciones fijas', () => {
    const { el } = crear(vacios, false);
    expect(el.querySelector('#f-periodo')).toBeNull();
    expect(el.querySelector('#f-seccion')).toBeNull();
  });

  it('elegir una opción emite los valores con el texto escrito', () => {
    const { el, emitidos } = crear({ ...vacios, q: 'a' });
    const sel = el.querySelector('#f-tipo') as HTMLSelectElement;
    sel.value = 'nomina';
    sel.dispatchEvent(new Event('change'));
    expect(emitidos.at(-1)).toEqual({ q: 'a', anio: '', mes: '', seccion: '', tipo: 'nomina' });
  });

  it('Limpiar filtros emite limpiar y está deshabilitado sin filtros', () => {
    const sin = crear();
    const boton = (e: HTMLElement) => Array.from(e.querySelectorAll('button')).find((b) => b.textContent?.trim() === 'Limpiar filtros') as HTMLButtonElement;
    expect(boton(sin.el).disabled).toBe(true);
    TestBed.resetTestingModule();
    const con = crear({ ...vacios, mes: '9' });
    boton(con.el).click();
    expect(con.limpiar).toHaveBeenCalled();
  });
});
