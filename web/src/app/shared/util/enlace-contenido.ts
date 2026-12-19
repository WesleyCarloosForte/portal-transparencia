export interface EnlaceContenido {
  interno: boolean;
  destino: string;
}

/** Solo acepta rutas internas ("/algo") o https. Cualquier otro valor (javascript:, http:, vacío) se ignora. */
export function enlaceContenido(valor: string | null | undefined): EnlaceContenido | null {
  const v = valor?.trim();
  if (!v) return null;
  if (v.startsWith('/') && !v.startsWith('//') && !v.includes('\\')) return { interno: true, destino: v };
  try {
    const u = new URL(v);
    return u.protocol === 'https:' ? { interno: false, destino: u.toString() } : null;
  } catch {
    return null;
  }
}
