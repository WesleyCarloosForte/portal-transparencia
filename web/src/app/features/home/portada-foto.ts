/**
 * Espera a que la foto de la portada (la primera <img> de la escena) termine de cargar y luego a un momento ocioso del navegador.
 * La bandera y el follaje cargan shaders, texturas y máscaras recién después: la foto va primero.
 */
export async function esperarFotoYOcio(anfitrion: HTMLElement): Promise<HTMLImageElement | null> {
  const img = anfitrion.parentElement?.querySelector('img') ?? null;
  if (img && !(img.complete && img.naturalWidth > 0)) {
    await new Promise<void>((res) => {
      img.addEventListener('load', () => res(), { once: true });
      img.addEventListener('error', () => res(), { once: true });
    });
  }
  await new Promise<void>((res) => {
    const ric = (window as unknown as { requestIdleCallback?: (f: () => void, o?: { timeout: number }) => number }).requestIdleCallback;
    if (ric) ric(() => res(), { timeout: 1500 }); else setTimeout(res, 200);
  });
  return img && img.complete && img.naturalWidth > 0 ? img : null;
}
