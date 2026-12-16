const CORREO = /^[^\s@<>"']+@[^\s@<>"']+\.[^\s@<>"']+$/;

/** Devuelve el correo en minúsculas solo si tiene forma válida; si no, null. */
export function correoValido(valor: string | null | undefined): string | null {
  const v = valor?.trim() ?? '';
  return CORREO.test(v) ? v : null;
}

/** Devuelve el número listo para `tel:` (dígitos y un "+" inicial) solo si tiene entre 6 y 15 dígitos y ningún carácter raro. */
export function telefonoParaEnlace(valor: string | null | undefined): string | null {
  const v = valor?.trim() ?? '';
  if (!/^\+?[\d\s().-]+$/.test(v)) return null;
  const digitos = v.replace(/\D/g, '');
  if (digitos.length < 6 || digitos.length > 15) return null;
  return (v.startsWith('+') ? '+' : '') + digitos;
}

/** Enlace de búsqueda en el mapa; la dirección viaja codificada. Sin dirección, null. */
export function enlaceMapa(direccion: string | null | undefined): string | null {
  const d = direccion?.trim();
  return d ? `https://www.openstreetmap.org/search?query=${encodeURIComponent(d)}` : null;
}
