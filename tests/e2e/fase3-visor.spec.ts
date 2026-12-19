import { BrowserContext, expect, Locator, Page, test } from '@playwright/test';
import { createHash } from 'node:crypto';
import {
  CELDA_HTML,
  EstadoAlmacenado,
  FichaPublicada,
  FILAS_CSV,
  Muestra,
  csvSintetico,
  iniciarSesionAdmin,
  mp4Sintetico,
  pdfSintetico,
  pptxSintetico,
  publicarFicha,
  svgSintetico,
  vigilarCsp,
  xlsxSintetico,
} from './visor-ayudas';

const MUESTRAS: Muestra[] = [
  { nombre: 'muestra.pdf', mime: 'application/pdf', bytes: pdfSintetico() },
  { nombre: 'muestra.csv', mime: 'text/csv', bytes: csvSintetico() },
  { nombre: 'muestra.svg', mime: 'image/svg+xml', bytes: svgSintetico() },
  { nombre: 'muestra.mp4', mime: 'video/mp4', bytes: mp4Sintetico() },
  { nombre: 'muestra.pptx', mime: 'application/vnd.openxmlformats-officedocument.presentationml.presentation', bytes: pptxSintetico() },
  { nombre: 'muestra.xlsx', mime: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet', bytes: xlsxSintetico() },
];

/** Las imágenes se muestran directamente en el sitio público: sin Ver, sin Descargar y sin nombre de archivo. */
/** Fotos y videos se muestran directo en la ficha (carrusel y reproductor), sin Ver ni nombre de archivo. */
const esImagenMuestra = (m: Muestra) => m.mime.startsWith('image/') || m.mime === 'video/mp4';

const sha256 = (b: Buffer) => createHash('sha256').update(b).digest('hex');
const bytesDe = (nombre: string) => MUESTRAS.find((m) => m.nombre === nombre)!.bytes;

test.describe.configure({ mode: 'serial' });

let ficha: FichaPublicada;
let estadoAdmin: EstadoAlmacenado;

test.beforeAll(async ({ browser }) => {
  estadoAdmin = await iniciarSesionAdmin(browser);
  const ctx = await browser.newContext({ storageState: estadoAdmin });
  try {
    ficha = await publicarFicha(ctx, `Visor sintetico ${Date.now()}`, MUESTRAS);
  } finally {
    await ctx.close();
  }
});

async function abrirFicha(ctx: BrowserContext): Promise<{ page: Page; csp: () => Promise<string[]> }> {
  const page = await ctx.newPage();
  const csp = await vigilarCsp(page);
  await page.goto(`/publicaciones/${ficha.slugId}`);
  await expect(page.getByRole('heading', { level: 1 })).toContainText('Visor sintetico');
  return { page, csp };
}

function dialogo(page: Page): Locator {
  return page.getByRole('dialog');
}

async function abrir(page: Page, nombre: string): Promise<void> {
  await page.getByRole('button', { name: `Ver ${nombre}`, exact: true }).click();
  await expect(dialogo(page)).toBeVisible();
  await expect(dialogo(page)).toHaveAccessibleName(nombre);
}

async function cerrar(page: Page): Promise<void> {
  await dialogo(page).getByRole('button', { name: 'Cerrar', exact: true }).click();
  await expect(dialogo(page)).toHaveCount(0);
}

test.describe('Fase 3 - visor publico de archivos (sin sesion)', () => {
  test('la ficha ofrece Ver (principal) y Descargar con nombre accesible completo; las imágenes se muestran sin esos botones', async ({ browser }) => {
    const ctx = await browser.newContext();
    try {
      const { page, csp } = await abrirFicha(ctx);
      for (const m of MUESTRAS) {
        if (esImagenMuestra(m)) {
          await expect(page.getByRole('button', { name: `Ver ${m.nombre}`, exact: true })).toHaveCount(0);
          await expect(page.getByRole('link', { name: `Descargar ${m.nombre}`, exact: true })).toHaveCount(0);
          await expect(page.getByText(m.nombre, { exact: true })).toHaveCount(0);
          continue;
        }
        const ver = page.getByRole('button', { name: `Ver ${m.nombre}`, exact: true });
        const descargar = page.getByRole('link', { name: `Descargar ${m.nombre}`, exact: true });
        await expect(ver).toBeVisible();
        await expect(descargar).toBeVisible();
        expect(((await ver.innerText()) ?? '').trim()).toBe('Ver');
        expect(((await descargar.innerText()) ?? '').trim()).toBe('Descargar');
        await expect(descargar).toHaveAttribute('href', new RegExp(`/archivos/${ficha.archivos[m.nombre]}/descargar$`));
      }
      expect(await csp()).toEqual([]);
    } finally {
      await ctx.close();
    }
  });

  test('PDF: se renderiza con pdf.js y se navega entre paginas', async ({ browser }) => {
    const ctx = await browser.newContext();
    try {
      const { page, csp } = await abrirFicha(ctx);
      await abrir(page, 'muestra.pdf');
      const d = dialogo(page);
      await expect(d.getByRole('img', { name: 'Página 1 de 3' })).toBeVisible({ timeout: 30_000 });
      // El canvas tiene pixeles oscuros: el rectangulo negro se dibujo de verdad.
      const oscuros = await d.locator('canvas').first().evaluate((c: HTMLCanvasElement) => {
        const px = c.getContext('2d')!.getImageData(0, 0, c.width, c.height).data;
        let n = 0;
        for (let i = 0; i < px.length; i += 4) if (px[i] < 40 && px[i + 3] > 200) n++;
        return n;
      });
      expect(oscuros).toBeGreaterThan(100);
      await expect(d.getByRole('spinbutton', { name: 'Número de página' })).toHaveValue('1');
      await d.getByRole('button', { name: 'Página siguiente' }).click();
      await expect(d.getByRole('spinbutton', { name: 'Número de página' })).toHaveValue('2');
      await expect(d.getByRole('img', { name: 'Página 2 de 3' })).toBeVisible();
      await cerrar(page);
      expect(await csp()).toEqual([]);
    } finally {
      await ctx.close();
    }
  });

  test('CSV: tabla paginada, pagina 2 y celda con HTML mostrada como texto', async ({ browser }) => {
    const ctx = await browser.newContext();
    try {
      const { page, csp } = await abrirFicha(ctx);
      await abrir(page, 'muestra.csv');
      const d = dialogo(page);
      const tabla = d.getByRole('region', { name: 'Contenido del archivo CSV' });
      await expect(tabla).toBeVisible();
      await expect(tabla.getByRole('columnheader')).toHaveText(['DEPENDENCIA', 'DETALLE', 'MONTO']);
      await expect(tabla.locator('tbody tr')).toHaveCount(50);
      await expect(tabla.locator('tbody tr').first()).toContainText('Fila 001');
      await expect(d.getByText(`1 / ${Math.ceil(FILAS_CSV / 50)}`)).toBeVisible();

      const sigueEnAnterior = d.getByRole('button', { name: 'Página anterior' });
      await expect(sigueEnAnterior).toBeDisabled();
      await d.getByRole('button', { name: 'Página siguiente' }).click();
      await expect(tabla.locator('tbody tr').first()).toContainText('Fila 051');
      await expect(d.getByText('2 / 3')).toBeVisible();

      // La celda con HTML se muestra literal: ni <img> ni <b> en el DOM de la tabla y sin ejecutar onerror.
      const celda = tabla.locator('tbody tr').first().locator('td').nth(1);
      await expect(celda).toHaveText(CELDA_HTML);
      await expect(tabla.locator('img, b, script')).toHaveCount(0);
      await page.waitForTimeout(500);
      expect(await page.evaluate(() => (window as unknown as { __xss?: number }).__xss)).toBeUndefined();

      await d.getByRole('button', { name: 'Página siguiente' }).click();
      await expect(tabla.locator('tbody tr')).toHaveCount(20);
      await expect(d.getByRole('button', { name: 'Página siguiente' })).toBeDisabled();
      await cerrar(page);
      expect(await csp()).toEqual([]);
    } finally {
      await ctx.close();
    }
  });

  test('SVG: se muestra directo en la ficha como <img> (sin modal, sin botones) y no se inserta en el HTML', async ({ browser }) => {
    const ctx = await browser.newContext();
    try {
      const { page, csp } = await abrirFicha(ctx);
      const img = page.locator('app-galeria-imagenes').getByRole('img', { name: /Visor sintetico .*, imagen/ });
      await expect(img).toBeVisible();
      await expect(img).toHaveAttribute('src', /\/descargar\?disposicion=inline$/);
      await expect.poll(() => img.evaluate((i: HTMLImageElement) => i.complete && i.naturalWidth)).toBe(120);
      await expect(page.locator('main svg[viewBox="0 0 120 80"]')).toHaveCount(0);
      await expect(dialogo(page)).toHaveCount(0);
      await expect(page.getByRole('button', { name: 'Ver muestra.svg', exact: true })).toHaveCount(0);
      await expect(page.getByRole('link', { name: 'Descargar muestra.svg', exact: true })).toHaveCount(0);
      expect(await csp()).toEqual([]);
    } finally {
      await ctx.close();
    }
  });

  test('MP4: reproductor directo en la ficha (sin modal ni Ver), Range 206 y descarga siempre disponible', async ({ browser }) => {
    const ctx = await browser.newContext();
    try {
      const page = await ctx.newPage();
      const csp = await vigilarCsp(page);
      const pedido = page.waitForResponse(
        (r) => r.url().includes(`/archivos/${ficha.archivos['muestra.mp4']}/descargar?disposicion=inline`)
      );
      await page.goto(`/publicaciones/${ficha.slugId}`);
      await expect(page.getByRole('heading', { level: 1 })).toContainText('Visor sintetico');
      const r = await pedido;
      expect([200, 206]).toContain(r.status());
      expect(r.headers()['content-type']).toContain('video/mp4');
      expect(r.headers()['content-disposition']).toMatch(/^inline/);
      expect(r.headers()['x-content-type-options']).toBe('nosniff');

      // La muestra sintetica no se puede decodificar: el reproductor falla y muestra el aviso breve (sin modal ni nombre de archivo).
      const reproductor = page.locator('app-reproductor-videos');
      await expect(reproductor.getByRole('status')).toHaveText(/No se pudo cargar el video\. Puede descargarlo\./);
      await expect(reproductor.locator('video')).toHaveCount(0);
      await expect(dialogo(page)).toHaveCount(0);
      await expect(page.getByRole('button', { name: 'Ver muestra.mp4', exact: true })).toHaveCount(0);
      await expect(page.getByText('muestra.mp4', { exact: true })).toHaveCount(0);
      // La muestra sintetica no se puede decodificar: se acepta el reproductor o el aviso breve, y la descarga sigue ahi.
      await expect(page.getByRole('link', { name: /^Descargar Visor sintetico .*, video$/ })).toBeVisible();

      // Range directo a traves de Nginx.
      const rango = await page.request.get(
        `/api/publico/publicaciones/${ficha.publicacionId}/archivos/${ficha.archivos['muestra.mp4']}/descargar?disposicion=inline`,
        { headers: { Range: 'bytes=100-199' } }
      );
      expect(rango.status()).toBe(206);
      expect(rango.headers()['content-range']).toBe(`bytes 100-199/${bytesDe('muestra.mp4').length}`);
      expect(Buffer.from(await rango.body()).equals(bytesDe('muestra.mp4').subarray(100, 200))).toBe(true);
      expect(await csp()).toEqual([]);
    } finally {
      await ctx.close();
    }
  });

  for (const nombre of ['muestra.pptx', 'muestra.xlsx']) {
    test(`${nombre}: muestra aviso sin vista previa y se descarga con el mismo SHA-256`, async ({ browser }) => {
      const ctx = await browser.newContext({ acceptDownloads: true });
      try {
        const { page, csp } = await abrirFicha(ctx);
        await abrir(page, nombre);
        const d = dialogo(page);
        await expect(d.getByRole('heading', { name: 'Este formato no se puede previsualizar' })).toBeVisible();
        await expect(d.getByText(`«${nombre}»`)).toBeVisible();
        await expect(d.locator('canvas, video, img, iframe, table')).toHaveCount(0);

        const [descarga] = await Promise.all([
          page.waitForEvent('download'),
          d.getByRole('link', { name: `Descargar ${nombre}`, exact: true }).click(),
        ]);
        expect(descarga.suggestedFilename()).toBe(nombre);
        const ruta = await descarga.path();
        const { readFileSync } = await import('node:fs');
        expect(sha256(readFileSync(ruta))).toBe(sha256(bytesDe(nombre)));

        // Aunque se pida inline, la API los sirve siempre como adjunto.
        const inline = await page.request.get(
          `/api/publico/publicaciones/${ficha.publicacionId}/archivos/${ficha.archivos[nombre]}/descargar?disposicion=inline`
        );
        expect(inline.status()).toBe(200);
        expect(inline.headers()['content-disposition']).toMatch(/^attachment/);
        expect(sha256(Buffer.from(await inline.body()))).toBe(sha256(bytesDe(nombre)));

        await cerrar(page);
        expect(await csp()).toEqual([]);
      } finally {
        await ctx.close();
      }
    });
  }

  test('teclado: Escape cierra, el foco vuelve al boton Ver, el fondo queda inerte y Tab no escapa del modal', async ({ browser }) => {
    const ctx = await browser.newContext();
    try {
      const { page, csp } = await abrirFicha(ctx);
      const ver = page.getByRole('button', { name: 'Ver muestra.pptx', exact: true });
      await ver.focus();
      await page.keyboard.press('Enter');
      await expect(dialogo(page)).toBeVisible();
      await expect(dialogo(page)).toBeFocused();
      expect(await page.evaluate(() => document.documentElement.style.overflow)).toBe('hidden');
      await expect(page.locator('main')).toHaveAttribute('inert', '');

      for (let i = 0; i < 6; i++) {
        await page.keyboard.press('Tab');
        expect(await page.evaluate(() => !!document.activeElement?.closest('[role="dialog"]'))).toBe(true);
      }
      await page.keyboard.press('Shift+Tab');
      expect(await page.evaluate(() => !!document.activeElement?.closest('[role="dialog"]'))).toBe(true);

      await page.keyboard.press('Escape');
      await expect(dialogo(page)).toHaveCount(0);
      await expect(ver).toBeFocused();
      expect(await page.evaluate(() => document.documentElement.style.overflow)).not.toBe('hidden');
      await expect(page.locator('main')).not.toHaveAttribute('inert', '');

      // Tambien con el visor del CSV (lector con controles propios).
      const verCsv = page.getByRole('button', { name: 'Ver muestra.csv', exact: true });
      await verCsv.focus();
      await page.keyboard.press('Enter');
      await expect(dialogo(page).getByRole('region', { name: 'Contenido del archivo CSV' })).toBeVisible();
      await page.keyboard.press('Escape');
      await expect(dialogo(page)).toHaveCount(0);
      await expect(verCsv).toBeFocused();
      expect(await csp()).toEqual([]);
    } finally {
      await ctx.close();
    }
  });

  test('360 px con pantalla tactil: sin desborde horizontal; Ver y Descargar de 44 px y botones del visor de unos 40x40 px', async ({ browser }) => {
    const ctx = await browser.newContext({
      viewport: { width: 360, height: 740 },
      hasTouch: true,
      isMobile: true,
      deviceScaleFactor: 2,
    });
    try {
      const { page, csp } = await abrirFicha(ctx);
      const sinDesborde = async (etiqueta: string) => {
        const m = await page.evaluate(() => ({
          doc: document.documentElement.scrollWidth - document.documentElement.clientWidth,
          cuerpo: document.body.scrollWidth - document.documentElement.clientWidth,
        }));
        expect(m.doc, `desborde del documento: ${etiqueta}`).toBeLessThanOrEqual(1);
        expect(m.cuerpo, `desborde del body: ${etiqueta}`).toBeLessThanOrEqual(1);
      };
      // Botones de texto de la ficha (Ver, Descargar): al menos 44 px de alto y ancho; los de icono del visor, unos 40 px.
      const tactilTexto = async (loc: Locator, etiqueta: string) => {
        const caja = await loc.boundingBox();
        expect(caja, etiqueta).not.toBeNull();
        expect(caja!.width, `ancho ${etiqueta}`).toBeGreaterThanOrEqual(44);
        expect(caja!.height, `alto ${etiqueta}`).toBeGreaterThanOrEqual(44);
      };
      const tactil = async (loc: Locator, etiqueta: string) => {
        const caja = await loc.boundingBox();
        expect(caja, etiqueta).not.toBeNull();
        expect(caja!.width, `ancho ${etiqueta}`).toBeGreaterThanOrEqual(38);
        expect(caja!.height, `alto ${etiqueta}`).toBeGreaterThanOrEqual(38);
        expect(caja!.width, `ancho ${etiqueta}`).toBeLessThanOrEqual(48);
        expect(caja!.height, `alto ${etiqueta}`).toBeLessThanOrEqual(48);
      };

      expect(await page.evaluate(() => matchMedia('(pointer: coarse)').matches)).toBe(true);
      await sinDesborde('ficha');
      for (const m of MUESTRAS.filter((x) => !esImagenMuestra(x))) {
        await tactilTexto(page.getByRole('button', { name: `Ver ${m.nombre}`, exact: true }), `Ver ${m.nombre}`);
        await tactilTexto(page.getByRole('link', { name: `Descargar ${m.nombre}`, exact: true }), `Descargar ${m.nombre}`);
      }

      // CSV (tabla ancha): el desplazamiento queda dentro de la tabla, no de la pagina.
      await page.getByRole('button', { name: 'Ver muestra.csv', exact: true }).tap();
      const d = dialogo(page);
      await expect(d.getByRole('region', { name: 'Contenido del archivo CSV' })).toBeVisible();
      await sinDesborde('visor CSV');
      await tactil(d.getByRole('button', { name: 'Cerrar', exact: true }), 'Cerrar');
      await tactil(d.getByRole('link', { name: 'Descargar muestra.csv', exact: true }), 'Descargar (visor)');
      await tactil(d.getByRole('button', { name: 'Página siguiente' }), 'Pagina siguiente (CSV)');
      const panel = await d.boundingBox();
      expect(panel!.width).toBeLessThanOrEqual(360);
      await d.getByRole('button', { name: 'Cerrar', exact: true }).tap();
      await expect(dialogo(page)).toHaveCount(0);

      // PDF: controles flotantes tactiles y sin desborde.
      await page.getByRole('button', { name: 'Ver muestra.pdf', exact: true }).tap();
      await expect(dialogo(page).getByRole('img', { name: 'Página 1 de 3' })).toBeVisible({ timeout: 30_000 });
      await sinDesborde('visor PDF');
      await tactil(dialogo(page).getByRole('button', { name: 'Página siguiente' }), 'Pagina siguiente (PDF)');
      await tactil(dialogo(page).getByRole('button', { name: 'Acercar' }), 'Acercar (PDF)');
      await dialogo(page).getByRole('button', { name: 'Cerrar', exact: true }).tap();
      await expect(dialogo(page)).toHaveCount(0);
      expect(await csp()).toEqual([]);
    } finally {
      await ctx.close();
    }
  });
});
