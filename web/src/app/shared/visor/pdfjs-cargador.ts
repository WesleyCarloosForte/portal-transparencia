import { InjectionToken } from '@angular/core';

/** Ruta pública de pdf.js servido por el propio sitio (ver "assets" en angular.json). Sin CDN. */
export const RUTA_PDFJS = '/pdfjs/';

// Compilación "legacy" de pdf.js: funciona también en navegadores móviles algo antiguos (la moderna exige APIs muy recientes).
type PdfjsLib = typeof import('pdfjs-dist/legacy/build/pdf.mjs');

/** Carga diferida de pdf.js y configuración del worker propio. Reemplazable en pruebas. */
export const PDFJS_CARGADOR = new InjectionToken<() => Promise<PdfjsLib>>('PDFJS_CARGADOR', {
  providedIn: 'root',
  factory: () => async () => {
    const lib = await import('pdfjs-dist/legacy/build/pdf.mjs');
    lib.GlobalWorkerOptions.workerSrc = `${RUTA_PDFJS}pdf.worker.min.mjs`;
    return lib;
  },
});
