/** Misma regla que la API: ruta interna "/..." (no "//") o URL https, sin espacios. */
export function enlaceValido(valor: string | null | undefined): boolean {
  const e = (valor ?? '').trim();
  if (!e) return true;
  if (e.length > 500 || /[\s\\\u0000-\u001f]/.test(e)) return false;
  if (e.startsWith('/')) return !e.startsWith('//');
  try {
    const u = new URL(e);
    return u.protocol === 'https:' && !!u.hostname && !u.username && !u.password;
  } catch {
    return false;
  }
}
