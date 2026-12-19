import { BrowserContext, expect, Locator, Page, test } from '@playwright/test';
import { createHash } from 'node:crypto';
import { EstadoAlmacenado, iniciarSesionAdmin, pdfSintetico } from './visor-ayudas';

/**
 * E2E del sitio público (etapa E8). Todos los datos son sintéticos y se crean por la API del panel con la sesión de
 * administración (mismo flujo enviar-revisión -> aprobar -> publicar que las demás suites). Cada ejecución usa su propio
 * sufijo y sus propias secciones, así que no depende de lo que ya haya en la base ni lo altera más allá de agregar fichas.
 */

const SUFIJO = String(Date.now());
const SLUG_NOTICIAS = 'noticias-y-actividades';
const PAGINAS_PUBLICAS = ['/', '/transparencia', '/noticias', '/servicios', '/autoridades', '/ciudad', '/contacto'];

const sha256 = (b: Buffer) => createHash('sha256').update(b).digest('hex');

async function xsrf(ctx: BrowserContext): Promise<string> {
  const c = (await ctx.cookies()).find((x) => x.name === 'XSRF-TOKEN');
  if (!c) throw new Error('No se encontró la cookie XSRF-TOKEN.');
  return decodeURIComponent(c.value);
}

interface ArchivoSintetico {
  nombre: string;
  mime: string;
  bytes: Buffer;
}

interface DatosFicha {
  titulo: string;
  moduloId: string;
  tipoDocumento: string | null;
  anio: number | null;
  mes: number | null;
  fechaDocumento: string | null;
  archivos: ArchivoSintetico[];
}

interface FichaCreada {
  slugId: string;
  id: string;
}

/** CSV mínimo y único por ficha (el contenido distinto evita colisiones por huella entre fichas). */
function csvUnico(etiqueta: string): ArchivoSintetico {
  return {
    nombre: `${etiqueta}.csv`,
    mime: 'text/csv',
    bytes: Buffer.from(`CARGO;DETALLE\nAuxiliar;${etiqueta}\nTecnico;${etiqueta}-2\n`, 'utf8'),
  };
}

async function asegurarModulo(ctx: BrowserContext, slug: string, nombre: string, orden: number): Promise<string> {
  const page = await ctx.newPage();
  try {
    await page.goto('/admin');
    const cabecera = { 'X-XSRF-TOKEN': await xsrf(ctx) };
    const lista = await page.request.get('/api/admin/modulos');
    expect(lista.ok(), await lista.text()).toBeTruthy();
    const j = await lista.json();
    const items: { id: string; slug: string }[] = Array.isArray(j) ? j : (j.items ?? []);
    const existente = items.find((m) => m.slug === slug);
    if (existente) return existente.id;
    const r = await page.request.post('/api/admin/modulos', { headers: cabecera, data: { slug, nombre, orden, visible: true } });
    expect(r.status(), await r.text()).toBe(201);
    return (await r.json()).id as string;
  } finally {
    await page.close();
  }
}

async function publicarFichaSintetica(ctx: BrowserContext, d: DatosFicha): Promise<FichaCreada> {
  const page = await ctx.newPage();
  try {
    await page.goto('/admin');
    const cabecera = { 'X-XSRF-TOKEN': await xsrf(ctx) };
    const ids: string[] = [];
    for (const a of d.archivos) {
      const r = await page.request.post('/api/admin/archivos', {
        headers: cabecera,
        multipart: { archivo: { name: a.nombre, mimeType: 'application/octet-stream', buffer: a.bytes } },
      });
      expect(r.status(), `${a.nombre}: ${await r.text()}`).toBe(201);
      ids.push((await r.json()).id as string);
    }
    const crear = await page.request.post('/api/admin/publicaciones', {
      headers: cabecera,
      data: {
        titulo: d.titulo,
        resumen: 'Ficha sintética del E2E del sitio público',
        referencia: null,
        procedencia: null,
        tipoDocumento: d.tipoDocumento,
        dependencia: null,
        fechaDocumento: d.fechaDocumento,
        tipoPeriodo: d.mes !== null ? 'mensual' : null,
        anioPeriodo: d.anio,
        numeroPeriodo: d.mes,
        modulosIds: [d.moduloId],
        archivos: d.archivos.map((a, i) => ({ archivoId: ids[i], orden: i + 1, etiqueta: a.nombre })),
        versionEsperada: null,
      },
    });
    expect(crear.status(), await crear.text()).toBe(201);
    let ficha = await crear.json();
    for (const accion of ['enviar-revision', 'aprobar', 'publicar']) {
      const t = await page.request.post(`/api/admin/publicaciones/${ficha.id}/${accion}`, {
        headers: cabecera,
        data: { versionEsperada: ficha.tokenConcurrencia },
      });
      expect(t.status(), `${accion}: ${await t.text()}`).toBe(200);
      ficha = await t.json();
    }
    return { slugId: ficha.slugId as string, id: ficha.id as string };
  } finally {
    await page.close();
  }
}

/** Títulos de los documentos de la lista, en el orden en que aparecen en pantalla. */
async function titulosEnLista(page: Page): Promise<string[]> {
  return (await page.locator('app-lista-documentos a.titulo').allInnerTexts()).map((t) => t.trim());
}

/** Abre el panel de filtros (Mes, Tipo, Limpiar filtros viven ahí). */
async function abrirFiltros(page: Page): Promise<void> {
  const boton = page.getByRole('button', { name: /^Filtros/ });
  if ((await boton.getAttribute('aria-expanded')) !== 'true') await boton.click();
  await expect(page.getByRole('group', { name: 'Filtros', exact: true })).toBeVisible();
}

async function cerrarFiltros(page: Page): Promise<void> {
  await page.keyboard.press('Escape');
  await expect(page.getByRole('group', { name: 'Filtros', exact: true })).toBeHidden();
}

// ---------------------------------------------------------------------------------------------------------------------
// Datos compartidos por las pruebas de transparencia (sección propia, solo con fichas de esta ejecución)
// ---------------------------------------------------------------------------------------------------------------------

const SLUG_SECCION = `fp-${SUFIJO}`;
let estadoAdmin: EstadoAlmacenado;

interface FichaMes {
  etiqueta: string;
  titulo: string;
  anio: number;
  mes: number;
  tipo: string;
  creada?: FichaCreada;
}

// Publicadas en desorden a propósito: el orden de creación no coincide con el período.
const FICHAS: FichaMes[] = [
  { etiqueta: 'marzo-2025', titulo: `FP ${SUFIJO} Marzo 2025`, anio: 2025, mes: 3, tipo: 'informe' },
  { etiqueta: 'enero-2026', titulo: `FP ${SUFIJO} Enero 2026`, anio: 2026, mes: 1, tipo: 'resolucion' },
  { etiqueta: 'diciembre-2024', titulo: `FP ${SUFIJO} Diciembre 2024`, anio: 2024, mes: 12, tipo: 'informe' },
  { etiqueta: 'noviembre-2025', titulo: `FP ${SUFIJO} Noviembre 2025`, anio: 2025, mes: 11, tipo: 'resolucion' },
  { etiqueta: 'abril-2026', titulo: `FP ${SUFIJO} Abril 2026`, anio: 2026, mes: 4, tipo: 'informe' },
];
const ORDEN_ESPERADO = [
  `FP ${SUFIJO} Abril 2026`,
  `FP ${SUFIJO} Enero 2026`,
  `FP ${SUFIJO} Noviembre 2025`,
  `FP ${SUFIJO} Marzo 2025`,
  `FP ${SUFIJO} Diciembre 2024`,
];

const TITULO_PDF = `FP ${SUFIJO} Con PDF`;
const TITULO_CSV = `FP ${SUFIJO} Con CSV`;
const TITULO_NOTICIA = `FP ${SUFIJO} Noticia sintetica`;
const PDF = pdfSintetico();
const NOMBRE_PDF = `fp-${SUFIJO}-informe.pdf`;
const CSV_LISTA = csvUnico(`fp-${SUFIJO}-tabla`);

test.describe.configure({ mode: 'serial' });

test.beforeAll(async ({ browser }) => {
  estadoAdmin = await iniciarSesionAdmin(browser);
  const ctx = await browser.newContext({ storageState: estadoAdmin });
  try {
    const moduloId = await asegurarModulo(ctx, SLUG_SECCION, `FP ${SUFIJO}`, 7);
    for (const f of FICHAS) {
      f.creada = await publicarFichaSintetica(ctx, {
        titulo: f.titulo,
        moduloId,
        tipoDocumento: f.tipo,
        anio: f.anio,
        mes: f.mes,
        fechaDocumento: null,
        archivos: [csvUnico(`fp-${SUFIJO}-${f.etiqueta}`)],
      });
    }
    // Un documento con PDF y otro con CSV, ambos en 2023 para tenerlos en un grupo propio.
    await publicarFichaSintetica(ctx, {
      titulo: TITULO_PDF,
      moduloId,
      tipoDocumento: 'documento',
      anio: 2023,
      mes: 6,
      fechaDocumento: null,
      archivos: [{ nombre: NOMBRE_PDF, mime: 'application/pdf', bytes: PDF }],
    });
    await publicarFichaSintetica(ctx, {
      titulo: TITULO_CSV,
      moduloId,
      tipoDocumento: 'documento',
      anio: 2023,
      mes: 5,
      fechaDocumento: null,
      archivos: [CSV_LISTA],
    });
    // Noticia: sección de noticias, tipo noticia y fecha del documento.
    const moduloNoticias = await asegurarModulo(ctx, SLUG_NOTICIAS, 'Noticias y actividades', 1);
    await publicarFichaSintetica(ctx, {
      titulo: TITULO_NOTICIA,
      moduloId: moduloNoticias,
      tipoDocumento: 'noticia',
      anio: null,
      mes: null,
      fechaDocumento: '2026-02-10',
      archivos: [csvUnico(`fp-${SUFIJO}-noticia`)],
    });
  } finally {
    await ctx.close();
  }
});

// ---------------------------------------------------------------------------------------------------------------------
// Lista de transparencia
// ---------------------------------------------------------------------------------------------------------------------

test.describe('Sitio público - lista por año', () => {
  test('meses publicados en desorden salen del más nuevo al más viejo, agrupados por año', async ({ browser }) => {
    const ctx = await browser.newContext();
    try {
      const page = await ctx.newPage();
      await page.goto(`/transparencia/${SLUG_SECCION}`);
      await page.getByRole('heading', { level: 1 }).waitFor();
      await expect(page.locator('app-lista-documentos a.titulo').first()).toBeVisible();

      // Solo las fichas de los meses (las de 2023 se verifican aparte).
      const todos = await titulosEnLista(page);
      const meses = todos.filter((t) => ORDEN_ESPERADO.includes(t));
      expect(meses).toEqual(ORDEN_ESPERADO);

      // Encabezados de año en orden descendente y cada ficha dentro de su año.
      const anios = (await page.locator('app-lista-documentos h2.anio').allInnerTexts()).map((t) => t.trim());
      expect(anios.slice(0, 4)).toEqual(['2026', '2025', '2024', '2023']);
      const grupo2025 = page.locator('section.grupo', { has: page.getByRole('heading', { level: 2, name: '2025' }) });
      expect(await grupo2025.locator('a.titulo').allInnerTexts()).toEqual([`FP ${SUFIJO} Noviembre 2025`, `FP ${SUFIJO} Marzo 2025`]);
      const grupo2026 = page.locator('section.grupo', { has: page.getByRole('heading', { level: 2, name: '2026' }) });
      expect(await grupo2026.locator('a.titulo').allInnerTexts()).toEqual([`FP ${SUFIJO} Abril 2026`, `FP ${SUFIJO} Enero 2026`]);
    } finally {
      await ctx.close();
    }
  });

  test('filtros por año (accesos directos), mes y tipo viven en la URL, Limpiar los quita y volver desde la ficha los conserva', async ({ browser }) => {
    const ctx = await browser.newContext();
    try {
      const page = await ctx.newPage();
      await page.goto(`/transparencia/${SLUG_SECCION}`);
      await expect(page.locator('app-lista-documentos a.titulo').first()).toBeVisible();

      // Año
      await page.getByRole('group', { name: 'Año', exact: true }).getByRole('button', { name: /^2025 \(/ }).click();
      await expect(page).toHaveURL(/[?&]anio=2025(&|$)/);
      await expect.poll(() => titulosEnLista(page)).toEqual([`FP ${SUFIJO} Noviembre 2025`, `FP ${SUFIJO} Marzo 2025`]);

      // Mes (encima del año)
      await abrirFiltros(page);
      await page.getByLabel('Mes', { exact: true }).selectOption('11');
      await cerrarFiltros(page);
      await expect(page).toHaveURL(/[?&]mes=11(&|$)/);
      await expect(page).toHaveURL(/[?&]anio=2025(&|$)/);
      await expect.poll(() => titulosEnLista(page)).toEqual([`FP ${SUFIJO} Noviembre 2025`]);

      // El filtro activo se ve como botón que lo quita; Limpiar quita todo de la URL y vuelve a la lista completa.
      await expect(page.getByRole('button', { name: 'Quitar filtro Mes: Noviembre' })).toBeVisible();
      await abrirFiltros(page);
      await page.getByRole('button', { name: 'Limpiar filtros' }).click();
      await cerrarFiltros(page);
      await expect(page).not.toHaveURL(/anio=|mes=|tipo=/);
      await expect(page.getByRole('group', { name: 'Año', exact: true }).getByRole('button', { name: 'Todos', exact: true })).toHaveAttribute('aria-pressed', 'true');
      await abrirFiltros(page);
      await expect(page.getByLabel('Mes', { exact: true })).toHaveValue('');
      await cerrarFiltros(page);
      await expect.poll(async () => (await titulosEnLista(page)).length).toBeGreaterThanOrEqual(ORDEN_ESPERADO.length);

      // Tipo: los informes de 2025 y 2026 y 2024 (no las resoluciones).
      await abrirFiltros(page);
      await page.getByRole('group', { name: 'Tipo de documento', exact: true }).getByRole('button', { name: /^Resolución \(/ }).click();
      await expect(page).toHaveURL(/[?&]tipo=resolucion(&|$)/);
      await cerrarFiltros(page);
      await expect.poll(() => titulosEnLista(page)).toEqual([`FP ${SUFIJO} Enero 2026`, `FP ${SUFIJO} Noviembre 2025`]);

      // Filtros combinados y ficha: al volver se conservan en URL, listas y resultado.
      await page.getByRole('group', { name: 'Año', exact: true }).getByRole('button', { name: /^2025 \(/ }).click();
      await expect.poll(() => titulosEnLista(page)).toEqual([`FP ${SUFIJO} Noviembre 2025`]);
      await page.getByRole('link', { name: `FP ${SUFIJO} Noviembre 2025` }).click();
      await expect(page).toHaveURL(/\/publicaciones\//);
      await expect(page.getByRole('heading', { level: 1 })).toHaveText(`FP ${SUFIJO} Noviembre 2025`);
      await page.getByRole('link', { name: /^Volver a/ }).click();
      await expect(page).toHaveURL(new RegExp(`/transparencia/${SLUG_SECCION}\\?.*tipo=resolucion`));
      await expect(page).toHaveURL(/[?&]anio=2025(&|$)/);
      await expect(page.getByRole('group', { name: 'Año', exact: true }).getByRole('button', { name: /^2025 \(/ })).toHaveAttribute('aria-pressed', 'true');
      await abrirFiltros(page);
      await expect(page.getByRole('group', { name: 'Tipo de documento', exact: true }).getByRole('button', { name: /^Resolución \(/ })).toHaveAttribute('aria-pressed', 'true');
      await cerrarFiltros(page);
      await expect.poll(() => titulosEnLista(page)).toEqual([`FP ${SUFIJO} Noviembre 2025`]);
    } finally {
      await ctx.close();
    }
  });

  test('desde la lista: Ver PDF (página pintada), Ver CSV (tabla) y Descargar', async ({ browser }) => {
    const ctx = await browser.newContext();
    try {
      const page = await ctx.newPage();
      await page.goto(`/transparencia/${SLUG_SECCION}?anio=2023`);
      await expect.poll(() => titulosEnLista(page)).toEqual(expect.arrayContaining([TITULO_PDF, TITULO_CSV]));
      const dialogo = page.getByRole('dialog');

      // PDF: el canvas tiene píxeles oscuros, o sea que la página se dibujó de verdad.
      await page.getByRole('button', { name: `Ver ${NOMBRE_PDF}`, exact: true }).click();
      await expect(dialogo).toBeVisible();
      await expect(dialogo.getByRole('img', { name: 'Página 1 de 3' })).toBeVisible({ timeout: 30_000 });
      const oscuros = await dialogo.locator('canvas').first().evaluate((c: HTMLCanvasElement) => {
        const px = c.getContext('2d')!.getImageData(0, 0, c.width, c.height).data;
        let n = 0;
        for (let i = 0; i < px.length; i += 4) if (px[i] < 40 && px[i + 3] > 200) n++;
        return n;
      });
      expect(oscuros).toBeGreaterThan(100);
      await dialogo.getByRole('button', { name: 'Cerrar', exact: true }).click();
      await expect(dialogo).toHaveCount(0);

      // CSV: tabla con sus columnas y filas.
      await page.getByRole('button', { name: `Ver ${CSV_LISTA.nombre}`, exact: true }).click();
      await expect(dialogo).toBeVisible();
      const tabla = dialogo.getByRole('region', { name: 'Contenido del archivo CSV' });
      await expect(tabla).toBeVisible();
      await expect(tabla.getByRole('columnheader')).toHaveText(['CARGO', 'DETALLE']);
      await expect(tabla.locator('tbody tr')).toHaveCount(2);
      await expect(tabla.locator('tbody tr').first()).toContainText('Auxiliar');
      await dialogo.getByRole('button', { name: 'Cerrar', exact: true }).click();
      await expect(dialogo).toHaveCount(0);

      // Descargar: llega como adjunto, con los mismos bytes.
      const enlace = page.getByRole('link', { name: `Descargar ${NOMBRE_PDF}`, exact: true });
      await expect(enlace).toBeVisible();
      const resp = await page.request.get((await enlace.getAttribute('href'))!);
      expect(resp.status()).toBe(200);
      expect(resp.headers()['content-disposition'] ?? '').toContain('attachment');
      expect(sha256(await resp.body())).toBe(sha256(PDF));
      const enlaceCsv = page.getByRole('link', { name: `Descargar ${CSV_LISTA.nombre}`, exact: true });
      const respCsv = await page.request.get((await enlaceCsv.getAttribute('href'))!);
      expect(respCsv.status()).toBe(200);
      expect(sha256(await respCsv.body())).toBe(sha256(CSV_LISTA.bytes));
    } finally {
      await ctx.close();
    }
  });

  test('la noticia aparece en /noticias y no en /transparencia', async ({ browser }) => {
    const ctx = await browser.newContext();
    try {
      const page = await ctx.newPage();
      await page.goto('/noticias');
      await page.locator('#n-q').fill(TITULO_NOTICIA);
      await page.getByRole('button', { name: 'Buscar', exact: true }).click();
      await expect(page.getByRole('link', { name: TITULO_NOTICIA })).toBeVisible();

      // El índice de transparencia la deja fuera, aunque la búsqueda coincida con su título.
      await page.goto(`/transparencia?q=${encodeURIComponent(TITULO_NOTICIA)}`);
      await expect(page.getByRole('status').filter({ hasText: /No hay publicaciones|0 documentos/ }).first()).toBeVisible();
      await expect(page.getByRole('link', { name: TITULO_NOTICIA })).toHaveCount(0);

      // Control: una ficha de transparencia sí sale por el mismo camino.
      await page.goto(`/transparencia?q=${encodeURIComponent(FICHAS[0].titulo)}`);
      await expect(page.getByRole('link', { name: FICHAS[0].titulo })).toBeVisible();
    } finally {
      await ctx.close();
    }
  });
});

// ---------------------------------------------------------------------------------------------------------------------
// Menú
// ---------------------------------------------------------------------------------------------------------------------

test.describe('Sitio público - menú', () => {
  test('el menú completo y el pie no tienen enlaces rotos', async ({ browser }) => {
    const ctx = await browser.newContext();
    try {
      const page = await ctx.newPage();
      await page.goto('/');
      await expect(page.getByRole('heading', { level: 1 })).toBeVisible();

      const menu = page.getByRole('navigation', { name: 'Principal', exact: true }).getByRole('link');
      await expect(menu).toHaveText(['Inicio', 'Servicios', 'Noticias', 'Autoridades', 'Transparencia', 'Contacto']);
      const internos = await page.locator('header a[href], footer a[href]').evaluateAll((els) =>
        [...new Set(els.map((e) => (e as HTMLAnchorElement).getAttribute('href') ?? '').filter((h) => h.startsWith('/')))]
      );
      expect(internos).toEqual(expect.arrayContaining(['/', '/servicios', '/noticias', '/autoridades', '/transparencia', '/contacto']));

      for (const ruta of internos) {
        const r = await page.goto(ruta);
        expect(r?.status() ?? 0, `Respuesta de ${ruta}`).toBeLessThan(400);
        await expect(page.getByRole('heading', { level: 1 }).first(), `h1 en ${ruta}`).toBeVisible();
        expect(await page.title(), `Título de ${ruta}`).not.toMatch(/No encontrado/i);
      }
      // Control: una ruta inexistente sí muestra la página de "no encontrado" (la comprobación detecta enlaces rotos).
      await page.goto(`/no-existe-${SUFIJO}`);
      await expect(page).toHaveTitle(/No encontrado/i);
    } finally {
      await ctx.close();
    }
  });

  test('menú móvil: pantalla completa, se abre con teclado, foco atrapado y Escape devuelve el foco', async ({ browser }) => {
    const ctx = await browser.newContext({ viewport: { width: 360, height: 800 } });
    try {
      const page = await ctx.newPage();
      await page.goto('/');
      const boton = page.getByRole('button', { name: 'Menú', exact: true });
      const dialogo = page.getByRole('dialog', { name: 'Menú principal' });
      await expect(boton).toBeVisible();
      await expect(boton).toHaveAttribute('aria-expanded', 'false');
      await expect(dialogo).toHaveCount(0);

      await boton.focus();
      await page.keyboard.press('Enter');
      await expect(dialogo).toBeVisible();
      await expect(boton).toHaveAttribute('aria-expanded', 'true');
      // A pantalla completa.
      const caja = await dialogo.boundingBox();
      expect(caja?.width).toBe(360);
      expect(caja?.height).toBe(800);
      await expect(dialogo.getByRole('button', { name: 'Cerrar' })).toBeFocused();

      // Seis entradas de primer nivel, cada una con área de toque de al menos 44 px y foco visible.
      const entradas = dialogo.locator('.n1');
      await expect(entradas).toHaveCount(6);
      for (let i = 0; i < 6; i++) {
        const e = entradas.nth(i);
        await e.focus();
        await expect(e).toBeFocused();
        expect((await e.boundingBox())!.height).toBeGreaterThanOrEqual(44);
        const contorno = await e.evaluate((el) => parseFloat(getComputedStyle(el).outlineWidth));
        expect(contorno, 'Foco visible en el menú').toBeGreaterThanOrEqual(2);
      }
      // Tab no sale del diálogo.
      for (let i = 0; i < 40; i++) {
        await page.keyboard.press('Tab');
        expect(await page.evaluate(() => !!document.activeElement?.closest('[role="dialog"]'))).toBe(true);
      }

      await page.keyboard.press('Escape');
      await expect(dialogo).toHaveCount(0);
      await expect(boton).toBeFocused();
      await expect(boton).toHaveAttribute('aria-expanded', 'false');

      // Elegir un enlace con teclado navega y deja el menú cerrado.
      await boton.click();
      await dialogo.getByRole('link', { name: 'Contacto' }).focus();
      await page.keyboard.press('Enter');
      await expect(page).toHaveURL(/\/contacto$/);
      await expect(dialogo).toHaveCount(0);
    } finally {
      await ctx.close();
    }
  });

  test('submenú de Transparencia: teclado, Escape devuelve el foco, clic fuera cierra y el enlace simple se conserva', async ({ browser }) => {
    const ctx = await browser.newContext({ viewport: { width: 1280, height: 800 } });
    try {
      const page = await ctx.newPage();
      await page.goto('/');
      const nav = page.getByRole('navigation', { name: 'Principal', exact: true });
      await expect(nav.getByRole('link', { name: 'Transparencia', exact: true })).toHaveAttribute('href', '/transparencia');
      const boton = nav.getByRole('button', { name: 'Categorías de Transparencia' });
      await expect(boton).toHaveAttribute('aria-expanded', 'false');

      await boton.focus();
      await page.keyboard.press('Enter');
      await expect(boton).toHaveAttribute('aria-expanded', 'true');
      const panel = page.locator('#submenu-transparencia');
      await expect(panel).toBeVisible();
      await expect(panel.getByRole('link').first()).toBeVisible();
      await expect(panel.getByRole('link', { name: /Noticias/ })).toHaveCount(0);

      await panel.getByRole('link').first().focus();
      await page.keyboard.press('Escape');
      await expect(panel).toBeHidden();
      await expect(boton).toBeFocused();

      await boton.click();
      await expect(panel).toBeVisible();
      // El panel cubre el título de la portada: se hace clic en una zona libre de la portada, fuera del panel y de los enlaces.
      await page.mouse.click(10, 600);
      await expect(panel).toBeHidden();

      await boton.click();
      const destino = await panel.getByRole('link').last().getAttribute('href');
      await panel.getByRole('link').last().click();
      await expect(page).toHaveURL(new RegExp(`${destino}$`));
      await expect(panel).toBeHidden();
    } finally {
      await ctx.close();
    }
  });

  test('submenú móvil: acordeón dentro del menú a pantalla completa, sin desborde horizontal', async ({ browser }) => {
    const ctx = await browser.newContext({ viewport: { width: 360, height: 800 } });
    try {
      const page = await ctx.newPage();
      await page.goto('/');
      await page.getByRole('button', { name: 'Menú', exact: true }).click();
      const dialogo = page.getByRole('dialog', { name: 'Menú principal' });
      const acordeon = dialogo.getByRole('button', { name: 'Transparencia', exact: true });
      await expect(acordeon).toHaveAttribute('aria-expanded', 'false');
      await acordeon.click();
      await expect(acordeon).toHaveAttribute('aria-expanded', 'true');
      const sub = page.locator('#submenu-transparencia-movil');
      await expect(sub.getByRole('link', { name: 'Ver todo Transparencia' })).toBeVisible();
      await expect(sub.getByRole('link').nth(1)).toBeVisible();
      const desborde = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth);
      expect(desborde).toBeLessThanOrEqual(1);
      await acordeon.click();
      await expect(sub).toBeHidden();
    } finally {
      await ctx.close();
    }
  });
});

// ---------------------------------------------------------------------------------------------------------------------
// Textos del sitio (panel -> página pública)
// ---------------------------------------------------------------------------------------------------------------------

test.describe('Sitio público - textos editables desde el panel', () => {
  test('crear y editar un texto lo muestra en /servicios; ocultarlo lo hace desaparecer', async ({ browser }) => {
    const admin = await browser.newContext({ storageState: estadoAdmin });
    const anon = await browser.newContext();
    const titulo = `Servicio E2E ${SUFIJO}`;
    const textoInicial = `Texto inicial ${SUFIJO}`;
    const textoEditado = `Texto editado ${SUFIJO}`;
    try {
      const panel = await admin.newPage();
      await panel.goto('/admin/contenidos');
      await expect(panel.getByRole('heading', { level: 1, name: 'Textos del sitio' })).toBeVisible();

      // Crear (grupo Servicios por defecto).
      await panel.locator('#c-titulo').fill(titulo);
      await panel.locator('#c-texto').fill(textoInicial);
      await panel.getByRole('button', { name: 'Crear texto' }).click();
      await expect(panel.locator('.alerta-ok')).toBeVisible();
      await expect(panel.getByText(titulo, { exact: true })).toBeVisible();

      const publica = await anon.newPage();
      await publica.goto('/servicios');
      await expect(publica.getByRole('heading', { name: titulo })).toBeVisible();
      await expect(publica.getByText(textoInicial)).toBeVisible();

      // Editar el texto.
      await panel.getByRole('button', { name: `Editar ${titulo}` }).click();
      await expect(panel.getByRole('heading', { level: 2, name: 'Editar texto' })).toBeVisible();
      await panel.locator('#c-texto').fill(textoEditado);
      await panel.getByRole('button', { name: 'Guardar cambios' }).click();
      await expect(panel.locator('.alerta-ok')).toBeVisible();

      await publica.reload();
      await expect(publica.getByText(textoEditado)).toBeVisible();
      await expect(publica.getByText(textoInicial)).toHaveCount(0);

      // Ocultar: desaparece de la página pública, pero sigue en el panel (nada se borra).
      await panel.getByRole('button', { name: `Ocultar ${titulo}` }).click();
      await expect(panel.getByRole('button', { name: `Mostrar ${titulo}` })).toBeVisible();
      await publica.reload();
      await expect(publica.getByRole('heading', { level: 1 })).toBeVisible();
      await expect(publica.getByText(titulo)).toHaveCount(0);
      await expect(publica.getByText(textoEditado)).toHaveCount(0);

      // Mostrarlo otra vez lo devuelve.
      await panel.getByRole('button', { name: `Mostrar ${titulo}` }).click();
      await expect(panel.getByRole('button', { name: `Ocultar ${titulo}` })).toBeVisible();
      await publica.reload();
      await expect(publica.getByRole('heading', { name: titulo })).toBeVisible();

      // Dejar el texto oculto al terminar para no ensuciar el sitio.
      await panel.getByRole('button', { name: `Ocultar ${titulo}` }).click();
      await expect(panel.getByRole('button', { name: `Mostrar ${titulo}` })).toBeVisible();
    } finally {
      await anon.close();
      await admin.close();
    }
  });
});

// ---------------------------------------------------------------------------------------------------------------------
// 360 px: sin desborde, etiquetas y foco visible
// ---------------------------------------------------------------------------------------------------------------------

test.describe('Sitio público - 360 px', () => {
  for (const ruta of PAGINAS_PUBLICAS) {
    test(`${ruta}: sin desborde, controles con etiqueta y foco visible`, async ({ browser }) => {
      const ctx = await browser.newContext({ viewport: { width: 360, height: 800 } });
      try {
        const page = await ctx.newPage();
        await page.goto(ruta);
        await page.waitForLoadState('networkidle');
        await expect(page.getByRole('heading', { level: 1 }).first()).toBeVisible();

        // 1) Sin scroll horizontal.
        const medidas = await page.evaluate(() => ({ ancho: document.documentElement.scrollWidth, visible: document.documentElement.clientWidth }));
        expect(medidas.ancho, `Desborde horizontal en ${ruta}`).toBeLessThanOrEqual(medidas.visible);

        // 2) Todo control visible tiene etiqueta (label for, aria-label o aria-labelledby).
        const sinEtiqueta = await page.evaluate(() =>
          Array.from(document.querySelectorAll('input, select, textarea'))
            .filter((el) => (el as HTMLElement).offsetParent !== null && (el as HTMLInputElement).type !== 'hidden')
            .filter((el) => {
              const id = el.getAttribute('id');
              const conFor = id ? document.querySelector(`label[for="${CSS.escape(id)}"]`) !== null : false;
              return !conFor && !el.getAttribute('aria-label') && !el.getAttribute('aria-labelledby');
            })
            .map((el) => el.outerHTML.slice(0, 80))
        );
        expect(sinEtiqueta, `Controles sin etiqueta en ${ruta}`).toEqual([]);

        // 3) Al tabular, cada elemento enfocado muestra un contorno de al menos 2 px.
        const sinFoco: string[] = [];
        let vistos = 0;
        for (let i = 0; i < 12; i++) {
          await page.keyboard.press('Tab');
          const estado = await page.evaluate(() => {
            const el = document.activeElement as HTMLElement | null;
            if (!el || el === document.body) return null;
            const st = getComputedStyle(el);
            const visible = (e: Element) => { const c = getComputedStyle(e); return c.outlineStyle !== 'none' && parseFloat(c.outlineWidth) >= 2; };
            // Las tarjetas de noticia dibujan el contorno en la tarjeta (article) y no en su enlace.
            const tarjeta = el.closest('article');
            return { etiqueta: `${el.tagName}.${el.className}`.slice(0, 60), ok: visible(el) || (tarjeta !== null && visible(tarjeta)) };
          });
          if (!estado) continue;
          vistos++;
          if (!estado.ok) sinFoco.push(estado.etiqueta);
        }
        expect(vistos, `No se pudo tabular en ${ruta}`).toBeGreaterThan(0);
        expect(sinFoco, `Elementos sin foco visible en ${ruta}`).toEqual([]);
      } finally {
        await ctx.close();
      }
    });
  }
});

// ---------------------------------------------------------------------------------------------------------------------
// Contraste del texto sobre la foto de portada (píxeles reales)
// ---------------------------------------------------------------------------------------------------------------------

interface MedidaContraste {
  nombre: string;
  ratio: number;
  minimo: number;
}

/**
 * Mide el contraste con píxeles reales: oculta el texto del elemento (color transparente), captura su caja ya con la foto y
 * el velo detrás, decodifica el PNG en el navegador (createImageBitmap + canvas, sin dependencias) y compara el color del
 * texto con el píxel de fondo más claro de la caja. Es la medida más desfavorable: si pasa AA ahí, pasa en todo el texto.
 */
async function medirContraste(page: Page, selector: Locator, nombre: string): Promise<MedidaContraste> {
  const objetivo = selector.first();
  await objetivo.scrollIntoViewIfNeeded();
  const estilo = await objetivo.evaluate((el) => {
    const st = getComputedStyle(el);
    return { color: st.color, px: parseFloat(st.fontSize), peso: parseInt(st.fontWeight, 10) };
  });
  await objetivo.evaluate((el) => {
    (el as HTMLElement).style.setProperty('color', 'transparent', 'important');
    (el as HTMLElement).style.setProperty('text-shadow', 'none', 'important');
  });
  const png = await objetivo.screenshot({ animations: 'disabled' });
  await objetivo.evaluate((el) => {
    (el as HTMLElement).style.removeProperty('color');
    (el as HTMLElement).style.removeProperty('text-shadow');
  });

  const peorFondo = await page.evaluate(async ({ base64 }) => {
    const bin = atob(base64);
    const bytes = new Uint8Array(bin.length);
    for (let i = 0; i < bin.length; i++) bytes[i] = bin.charCodeAt(i);
    const bmp = await createImageBitmap(new Blob([bytes], { type: 'image/png' }));
    const c = document.createElement('canvas');
    c.width = bmp.width;
    c.height = bmp.height;
    const g = c.getContext('2d')!;
    g.drawImage(bmp, 0, 0);
    const d = g.getImageData(0, 0, c.width, c.height).data;
    const lin = (v: number) => {
      const s = v / 255;
      return s <= 0.03928 ? s / 12.92 : ((s + 0.055) / 1.055) ** 2.4;
    };
    let max = -1;
    let rgb: number[] = [0, 0, 0];
    for (let i = 0; i < d.length; i += 4) {
      const l = 0.2126 * lin(d[i]) + 0.7152 * lin(d[i + 1]) + 0.0722 * lin(d[i + 2]);
      if (l > max) {
        max = l;
        rgb = [d[i], d[i + 1], d[i + 2]];
      }
    }
    return { luz: max, rgb, pixeles: d.length / 4 };
  }, { base64: png.toString('base64') });
  expect(peorFondo.pixeles, `Captura vacía de ${nombre}`).toBeGreaterThan(100);

  const m = estilo.color.match(/rgba?\((\d+),\s*(\d+),\s*(\d+)/);
  expect(m, `Color no interpretable de ${nombre}: ${estilo.color}`).not.toBeNull();
  const lin = (v: number) => {
    const s = v / 255;
    return s <= 0.03928 ? s / 12.92 : ((s + 0.055) / 1.055) ** 2.4;
  };
  const luzTexto = 0.2126 * lin(Number(m![1])) + 0.7152 * lin(Number(m![2])) + 0.0722 * lin(Number(m![3]));
  const ratio = (Math.max(luzTexto, peorFondo.luz) + 0.05) / (Math.min(luzTexto, peorFondo.luz) + 0.05);
  const grande = estilo.px >= 24 || (estilo.peso >= 700 && estilo.px >= 18.66);
  return { nombre, ratio, minimo: grande ? 3 : 4.5 };
}

test.describe('Sitio público - contraste sobre la foto de portada', () => {
  for (const [nombre, ancho, alto] of [['escritorio', 1280, 800], ['móvil', 360, 800]] as const) {
    test(`AA del título, la bajada y la etiqueta del buscador (${nombre})`, async ({ browser }) => {
      const ctx = await browser.newContext({ viewport: { width: ancho, height: alto } });
      try {
        const page = await ctx.newPage();
        await page.goto('/');
        await page.waitForLoadState('networkidle');
        const hero = page.locator('section.hero');
        await expect(hero.locator('img').first()).toBeVisible();
        // La foto tiene que haber cargado de verdad, o se mediría solo el color de respaldo.
        expect(await hero.locator('img').first().evaluate((i: HTMLImageElement) => i.complete && i.naturalWidth > 0)).toBeTruthy();

        const medidas = [
          await medirContraste(page, hero.getByRole('heading', { level: 1 }), 'título h1'),
          await medirContraste(page, hero.locator('.frase'), 'bajada'),
          await medirContraste(page, hero.locator('label[for="buscar-portada"]'), 'etiqueta del buscador'),
        ];
        console.log(`Contraste ${nombre}: ${medidas.map((x) => `${x.nombre}=${x.ratio.toFixed(2)} (mín ${x.minimo})`).join('; ')}`);
        for (const x of medidas) {
          expect(x.ratio, `${x.nombre} (${nombre}) ${x.ratio.toFixed(2)}:1`).toBeGreaterThanOrEqual(x.minimo);
        }
      } finally {
        await ctx.close();
      }
    });
  }
});
