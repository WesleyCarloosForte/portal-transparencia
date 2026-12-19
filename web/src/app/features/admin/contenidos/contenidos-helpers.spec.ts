import { claveDesdeTitulo } from './clave-desde-titulo';
import { enlaceValido } from './enlace-valido';

describe('claveDesdeTitulo', () => {
  it('quita tildes y signos y usa guiones', () => {
    expect(claveDesdeTitulo('  Atención al Contribuyente (Año 2026)! ')).toBe('atencion-al-contribuyente-ano-2026');
  });
  it('limita a 100 caracteres sin guion final', () => {
    const c = claveDesdeTitulo('a '.repeat(80));
    expect(c.length).toBeLessThanOrEqual(100);
    expect(c.endsWith('-')).toBe(false);
  });
});

describe('enlaceValido', () => {
  it('acepta vacío, ruta interna y https', () => {
    expect(enlaceValido('')).toBe(true);
    expect(enlaceValido('/transparencia')).toBe(true);
    expect(enlaceValido('https://ejemplo.gov.py/x')).toBe(true);
  });
  it('rechaza //, http, javascript, espacios y barra invertida', () => {
    for (const e of ['//x.com', 'http://x.com', 'javascript:alert(1)', '/a b', '/a\\b', 'x.com']) expect(enlaceValido(e)).toBe(false);
  });
});
