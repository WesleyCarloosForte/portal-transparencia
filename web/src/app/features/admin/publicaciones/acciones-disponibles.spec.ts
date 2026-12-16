import { accionesDisponibles } from './acciones-disponibles';

const con = (...p: string[]) => (x: string) => p.includes(x);
const ESCRITOR = ['publications.write', 'publications.approve', 'publications.publish', 'publications.retire'];

describe('accionesDisponibles', () => {
  it('ficha nueva con permisos completos: guardar y publicar ahora', () => {
    const a = accionesDisponibles(null, true, con(...ESCRITOR));
    expect(a.guardar).toBe(true);
    expect(a.publicarAhora).toBe(true);
    expect(a.retirar).toBe(false);
  });
  it('solo lectura no ve ninguna accion', () => {
    const a = accionesDisponibles('draft', true, con('publications.read'));
    expect(Object.values(a).every((v) => v === false)).toBe(true);
  });
  it('borrador: enviar y guardar; aprobada: publicar y rechazar', () => {
    const borrador = accionesDisponibles('draft', true, con(...ESCRITOR));
    expect(borrador.enviar).toBe(true);
    expect(borrador.publicar).toBe(false);
    const aprobada = accionesDisponibles('approved', true, con(...ESCRITOR));
    expect(aprobada.publicar).toBe(true);
    expect(aprobada.rechazar).toBe(true);
    expect(aprobada.guardar).toBe(false);
  });
  it('publicada: nueva version y retirar; archivada: nada', () => {
    const p = accionesDisponibles('published', true, con(...ESCRITOR));
    expect(p.nuevaVersion).toBe(true);
    expect(p.retirar).toBe(true);
    const x = accionesDisponibles('archived', false, con(...ESCRITOR));
    expect(Object.values(x).every((v) => v === false)).toBe(true);
  });
  it('publicar ahora exige los tres permisos', () => {
    expect(accionesDisponibles('draft', true, con('publications.write', 'publications.approve')).publicarAhora).toBe(false);
  });
  it('quien solo puede retirar ve solo retirar', () => {
    const a = accionesDisponibles('published', true, con('publications.retire'));
    expect(a.retirar).toBe(true);
    expect(a.nuevaVersion).toBe(false);
  });
});
