import { Browser, BrowserContext, expect, Page } from '@playwright/test';
import { execFileSync } from 'node:child_process';
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { generarCodigoTotp } from './totp';

/** Ayudas de la suite del visor publico. Todas las muestras son sinteticas: ningun dato real entra al repositorio. */

const ADMIN_EMAIL = process.env.ADMIN_EMAIL ?? 'admin@puertoadela.gov.py';
const RUTA_SECRETO_ADMIN = resolve(__dirname, '.admin-totp');

export type EstadoAlmacenado = Awaited<ReturnType<BrowserContext['storageState']>>;

/** Inicia sesion como admin (MFA TOTP) y devuelve el estado de almacenamiento para reutilizarlo. */
export async function iniciarSesionAdmin(browser: Browser): Promise<EstadoAlmacenado> {
  const password = process.env.ADMIN_PASSWORD;
  if (!password) throw new Error('Defina ADMIN_PASSWORD en el entorno antes de ejecutar los tests E2E.');
  const ctx = await browser.newContext();
  const page = await ctx.newPage();
  await page.goto('/admin/ingresar');
  await page.locator('#email').fill(ADMIN_EMAIL);
  await page.locator('#password').fill(password);
  await page.getByRole('button', { name: 'Ingresar' }).click();

  const campoMfa = page.locator('#codigoMfa');
  const generar = page.getByRole('button', { name: 'Generar clave' });
  await expect(campoMfa.or(generar)).toBeVisible();
  if (await generar.isVisible()) {
    await generar.click();
    const secreto = (await page.locator('code.secreto').first().innerText()).trim();
    mkdirSync(dirname(RUTA_SECRETO_ADMIN), { recursive: true });
    writeFileSync(RUTA_SECRETO_ADMIN, secreto, 'utf8');
    await page.locator('#codigo').fill(await generarCodigoTotp(secreto));
    await page.getByRole('button', { name: 'Activar' }).click();
  } else {
    if (!existsSync(RUTA_SECRETO_ADMIN)) throw new Error(`El admin tiene MFA activo pero no existe ${RUTA_SECRETO_ADMIN}.`);
    await campoMfa.fill(await generarCodigoTotp(readFileSync(RUTA_SECRETO_ADMIN, 'utf8').trim()));
    await page.getByRole('button', { name: 'Verificar código' }).click();
  }
  await expect(page).toHaveURL(/\/admin$/);
  const estado = await ctx.storageState();
  await ctx.close();
  return estado;
}

export interface Muestra {
  nombre: string;
  mime: string;
  bytes: Buffer;
}

/** PDF minimo valido de 3 paginas con un rectangulo negro (no depende de fuentes) y un texto. */
export function pdfSintetico(): Buffer {
  const objetos: string[] = [];
  const paginas = 3;
  objetos.push('<< /Type /Catalog /Pages 2 0 R >>');
  const kids = Array.from({ length: paginas }, (_, i) => `${3 + i * 2} 0 R`).join(' ');
  objetos.push(`<< /Type /Pages /Kids [${kids}] /Count ${paginas} >>`);
  for (let i = 0; i < paginas; i++) {
    const contenido = `0 0 0 rg 50 600 200 100 re f BT /F1 24 Tf 60 500 Td (Pagina ${i + 1} sintetica) Tj ET`;
    objetos.push(`<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents ${4 + i * 2} 0 R /Resources << /Font << /F1 << /Type /Font /Subtype /Type1 /BaseFont /Helvetica >> >> >> >>`);
    objetos.push(`<< /Length ${contenido.length} >>\nstream\n${contenido}\nendstream`);
  }
  let pdf = '%PDF-1.4\n';
  const offsets: number[] = [];
  objetos.forEach((o, i) => {
    offsets.push(pdf.length);
    pdf += `${i + 1} 0 obj\n${o}\nendobj\n`;
  });
  const xref = pdf.length;
  pdf += `xref\n0 ${objetos.length + 1}\n0000000000 65535 f \n`;
  for (const off of offsets) pdf += `${String(off).padStart(10, '0')} 00000 n \n`;
  pdf += `trailer\n<< /Size ${objetos.length + 1} /Root 1 0 R >>\nstartxref\n${xref}\n%%EOF\n`;
  return Buffer.from(pdf, 'latin1');
}

export const FILAS_CSV = 120;
export const CELDA_HTML = '<img src=x onerror="window.__xss=1"><b>negrita</b>';

/** CSV UTF-8 de 120 filas (3 paginas de 50). La fila 51 lleva una celda con HTML que debe mostrarse como texto. */
export function csvSintetico(): Buffer {
  const filas = ['DEPENDENCIA;DETALLE;MONTO'];
  for (let i = 1; i <= FILAS_CSV; i++) {
    const n = String(i).padStart(3, '0');
    const detalle = i === 51 ? `"${CELDA_HTML.replace(/"/g, '""')}"` : `Detalle ficticio ${n}`;
    filas.push(`Fila ${n};${detalle};${i * 10}`);
  }
  return Buffer.from(filas.join('\n') + '\n', 'utf8');
}

export function svgSintetico(): Buffer {
  return Buffer.from(
    '<?xml version="1.0" encoding="UTF-8"?><svg xmlns="http://www.w3.org/2000/svg" width="120" height="80" viewBox="0 0 120 80">' +
      '<rect width="120" height="80" fill="#1b2733"/><circle cx="60" cy="40" r="25" fill="#fff"/></svg>',
    'utf8'
  );
}

/** Cabecera MP4 (caja ftyp) seguida de bytes deterministas: valida por contenido pero no es reproducible. */
export function mp4Sintetico(): Buffer {
  const b = Buffer.alloc(120_000);
  b.writeUInt32BE(24, 0);
  b.write('ftypisom', 4, 'ascii');
  for (let i = 24; i < b.length; i++) b[i] = (i * 31 + 7) & 0xff;
  return b;
}

function zipOoxml(partes: Record<string, string>): Buffer {
  const script = [
    'import zipfile, sys, json, io',
    'partes = json.loads(sys.argv[1])',
    'b = io.BytesIO()',
    'with zipfile.ZipFile(b, "w", zipfile.ZIP_DEFLATED) as z:',
    '    for n, c in partes.items():',
    '        z.writestr(n, c)',
    'sys.stdout.buffer.write(b.getvalue())',
  ].join('\n');
  return execFileSync('python3', ['-c', script, JSON.stringify(partes)], { maxBuffer: 8 * 1024 * 1024 });
}

export function pptxSintetico(): Buffer {
  return zipOoxml({
    '[Content_Types].xml': '<?xml version="1.0"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"/>',
    'ppt/presentation.xml': '<?xml version="1.0"?><p:presentation xmlns:p="http://schemas.openxmlformats.org/presentationml/2006/main"/>',
  });
}

export function xlsxSintetico(): Buffer {
  return zipOoxml({
    '[Content_Types].xml': '<?xml version="1.0"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"/>',
    'xl/workbook.xml': '<?xml version="1.0"?><workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"/>',
  });
}

async function xsrf(ctx: BrowserContext): Promise<string> {
  const c = (await ctx.cookies()).find((x) => x.name === 'XSRF-TOKEN');
  if (!c) throw new Error('No se encontro la cookie XSRF-TOKEN.');
  return decodeURIComponent(c.value);
}

export interface FichaPublicada {
  slugId: string;
  publicacionId: string;
  archivos: Record<string, string>; // nombre -> archivoId
}

/** Sube las muestras por la API admin, crea una ficha y la lleva a "publicada". Devuelve su slug publico. */
export async function publicarFicha(ctx: BrowserContext, titulo: string, muestras: Muestra[]): Promise<FichaPublicada> {
  const page = await ctx.newPage();
  try {
    await page.goto('/admin');
    const cabecera = { 'X-XSRF-TOKEN': await xsrf(ctx) };

    const modulo = await page.request.post('/api/admin/modulos', {
      headers: cabecera,
      data: { nombre: `Visor ${Date.now()}`, orden: 5 },
    });
    expect(modulo.status(), await modulo.text()).toBe(201);
    const moduloId: string = (await modulo.json()).id;

    const archivos: Record<string, string> = {};
    for (const m of muestras) {
      const r = await page.request.post('/api/admin/archivos', {
        headers: cabecera,
        multipart: { archivo: { name: m.nombre, mimeType: 'application/octet-stream', buffer: m.bytes } },
      });
      expect(r.status(), `${m.nombre}: ${await r.text()}`).toBe(201);
      archivos[m.nombre] = (await r.json()).id;
    }

    const crear = await page.request.post('/api/admin/publicaciones', {
      headers: cabecera,
      data: {
        titulo,
        resumen: 'Ficha sintetica del visor',
        referencia: null,
        procedencia: null,
        tipoDocumento: null,
        dependencia: null,
        fechaDocumento: null,
        tipoPeriodo: null,
        anioPeriodo: null,
        numeroPeriodo: null,
        modulosIds: [moduloId],
        archivos: muestras.map((m, i) => ({ archivoId: archivos[m.nombre], orden: i + 1, etiqueta: m.nombre })),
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
    return { slugId: ficha.slugId, publicacionId: ficha.id, archivos };
  } finally {
    await page.close();
  }
}

/** Registra violaciones de CSP (evento del navegador) y mensajes de consola "Refused to ...". */
export async function vigilarCsp(page: Page): Promise<() => Promise<string[]>> {
  const consola: string[] = [];
  page.on('console', (m) => {
    const t = m.text();
    if (/Content Security Policy|Refused to/i.test(t)) consola.push(t);
  });
  await page.addInitScript(() => {
    (window as unknown as { __csp: string[] }).__csp = [];
    document.addEventListener('securitypolicyviolation', (e) => {
      (window as unknown as { __csp: string[] }).__csp.push(`${e.violatedDirective} ${e.blockedURI}`);
    });
  });
  return async () => {
    const dom = await page.evaluate(() => (window as unknown as { __csp?: string[] }).__csp ?? []);
    return [...dom, ...consola];
  };
}
