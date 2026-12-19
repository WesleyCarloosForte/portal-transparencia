import { Browser, BrowserContext, expect, Page, test } from '@playwright/test';
import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { request as httpRequest } from 'node:http';
import { dirname, join, resolve } from 'node:path';
import { generarCodigoTotp } from './totp';

const ADMIN_EMAIL = process.env.ADMIN_EMAIL ?? 'admin@puertoadela.gov.py';
const ADMIN_PASSWORD = process.env.ADMIN_PASSWORD;
if (!ADMIN_PASSWORD) {
  throw new Error('Defina ADMIN_PASSWORD en el entorno antes de ejecutar los tests E2E.');
}

const RUTA_SECRETO_ADMIN = resolve(__dirname, '.admin-totp');
const NOMINAS_ZIP_PATH = process.env.NOMINAS_ZIP_PATH ?? '';
const SCREENSHOTS_DIR = process.env.E2E_SCREENSHOTS_DIR ?? '';

const E2E_BASE_URL = process.env.E2E_BASE_URL ?? 'http://localhost:8080';
const TAMANO_SINTETICO_26_MB = 26 * 1024 * 1024; // > antiguo tope 25 MB, valido bajo nuevo tope 200 MB
const TAMANO_EXCEDIDO_API_BYTES = 202 * 1024 * 1024; // > 200 MiB API (209_715_200 + 1 MiB), < 205m Nginx
const TAMANO_EXCEDIDO_NGINX_BYTES = 206 * 1024 * 1024; // > 205m Nginx

type StorageState = Awaited<ReturnType<BrowserContext['storageState']>>;
let adminStorageState: StorageState | null = null;

function sha256Hex(bytes: Buffer): string {
  return createHash('sha256').update(bytes).digest('hex');
}

function guardarSecretoAdmin(secreto: string): void {
  mkdirSync(dirname(RUTA_SECRETO_ADMIN), { recursive: true });
  writeFileSync(RUTA_SECRETO_ADMIN, secreto.trim(), 'utf8');
}

function leerSecretoAdmin(): string {
  if (!existsSync(RUTA_SECRETO_ADMIN)) {
    throw new Error(`El admin ya tiene MFA activo pero no existe ${RUTA_SECRETO_ADMIN}.`);
  }
  return readFileSync(RUTA_SECRETO_ADMIN, 'utf8').trim();
}

async function obtenerEstadoAdmin(browser: Browser): Promise<StorageState> {
  if (adminStorageState) return adminStorageState;

  const ctx = await browser.newContext();
  const page = await ctx.newPage();
  await page.goto('/admin/ingresar');
  await page.locator('#email').fill(ADMIN_EMAIL);
  await page.locator('#password').fill(ADMIN_PASSWORD);
  await page.getByRole('button', { name: 'Ingresar' }).click();

  const campoMfaLogin = page.locator('#codigoMfa');
  const botonGenerarMfa = page.getByRole('button', { name: 'Generar clave' });
  await expect(campoMfaLogin.or(botonGenerarMfa)).toBeVisible();

  if (await botonGenerarMfa.isVisible()) {
    await botonGenerarMfa.click();
    const secreto = (await page.locator('code.secreto').first().innerText()).trim();
    expect(secreto.length).toBeGreaterThanOrEqual(16);
    guardarSecretoAdmin(secreto);

    const codigo = await generarCodigoTotp(secreto);
    await page.locator('#codigo').fill(codigo);
    await page.getByRole('button', { name: 'Activar' }).click();
    await expect(page).toHaveURL(/\/admin$/);
  } else {
    const secreto = leerSecretoAdmin();
    const codigo = await generarCodigoTotp(secreto);
    await campoMfaLogin.fill(codigo);
    await page.getByRole('button', { name: 'Verificar código' }).click();
    await expect(page).toHaveURL(/\/admin$/);
  }

  adminStorageState = await ctx.storageState();
  await ctx.close();
  return adminStorageState;
}

async function nuevoContextoAdmin(browser: Browser): Promise<{ ctx: BrowserContext; page: Page }> {
  const storageState = await obtenerEstadoAdmin(browser);
  const ctx = await browser.newContext({ storageState });
  const page = await ctx.newPage();
  return { ctx, page };
}

async function obtenerXsrfToken(ctx: BrowserContext): Promise<string> {
  const cookies = await ctx.cookies();
  const xsrf = cookies.find((c) => c.name === 'XSRF-TOKEN');
  if (!xsrf) {
    throw new Error('No se encontró la cookie XSRF-TOKEN en el contexto autenticado.');
  }
  return decodeURIComponent(xsrf.value);
}

function construirCsvSinteticoDeterminista(tamanoObjetivoBytes: number): Buffer {
  const encabezado = Buffer.from('dependencia;periodo;categoria;importe\n', 'utf8');
  const fila = Buffer.from('Secretaria General;2026-01;Sueldos;1000000\n', 'utf8');
  const chunks: Buffer[] = [encabezado];
  let acumulado = encabezado.length;
  while (acumulado + fila.length <= tamanoObjetivoBytes) {
    chunks.push(fila);
    acumulado += fila.length;
  }
  const restante = tamanoObjetivoBytes - acumulado;
  if (restante > 0) {
    // Completa hasta el byte exacto manteniendo las 4 columnas y salto de línea final.
    const prefijo = 'Area;2026-01;Ajuste;';
    const rellenoLen = Math.max(0, restante - prefijo.length - 1);
    const lineaFinal = Buffer.from(`${prefijo}${'0'.repeat(rellenoLen)}\n`, 'utf8');
    chunks.push(lineaFinal.subarray(0, restante));
  }
  return Buffer.concat(chunks);
}

function leerEntradaZipPorNombre(
  zipPath: string,
  patronPython: string,
  nombrePorDefecto: string
): { nombreArchivo: string; bytes: Buffer; sha256: string } {
  const scriptList = [
    'import zipfile, fnmatch, sys',
    'with zipfile.ZipFile(sys.argv[1]) as z:',
    `    names = sorted(n for n in z.namelist() if ${patronPython})`,
    '    if not names:',
    '        sys.exit(2)',
    '    print(names[0])',
  ].join('\n');
  const entradaZip = execFileSync('python3', ['-c', scriptList, zipPath], { encoding: 'utf8' }).trim();
  const scriptRead = [
    'import zipfile, sys',
    'with zipfile.ZipFile(sys.argv[1]) as z:',
    '    sys.stdout.buffer.write(z.read(sys.argv[2]))',
  ].join('\n');
  const bytes = execFileSync('python3', ['-c', scriptRead, zipPath, entradaZip], {
    maxBuffer: 64 * 1024 * 1024,
  });
  const nombreArchivo = entradaZip.split('/').pop() ?? nombrePorDefecto;
  return { nombreArchivo, bytes, sha256: sha256Hex(bytes) };
}

function leerPrimerCsvSiccaDelZip(zipPath: string): { nombreArchivo: string; bytes: Buffer; sha256: string } {
  return leerEntradaZipPorNombre(zipPath, 'fnmatch.fnmatch(n.lower(), "*sicca*.csv")', 'planilla-sicca.csv');
}

function leerPdfOrdenanzaTributariaDelZip(zipPath: string): { nombreArchivo: string; bytes: Buffer; sha256: string } {
  return leerEntradaZipPorNombre(
    zipPath,
    'n.lower().endswith("ordenanza-tributaria-2022.pdf")',
    'ORDENANZA-TRIBUTARIA-2022.pdf'
  );
}

async function subirMultipartStreamConTamano(
  baseUrl: string,
  cookieHeader: string,
  xsrfToken: string,
  nombreArchivo: string,
  tamanoArchivoBytes: number
): Promise<{ status: number; body: string }> {
  const url = new URL('/api/admin/archivos', baseUrl);
  const boundary = `----e2e-boundary-${Date.now()}`;
  const pre = Buffer.from(
    `--${boundary}\r\nContent-Disposition: form-data; name="archivo"; filename="${nombreArchivo}"\r\nContent-Type: text/csv\r\n\r\n`,
    'utf8'
  );
  const post = Buffer.from(`\r\n--${boundary}--\r\n`, 'utf8');
  const contentLength = pre.length + tamanoArchivoBytes + post.length;

  return new Promise((resolvePromise, rejectPromise) => {
    let terminado = false;
    let respondido = false;
    const req = httpRequest(
      {
        hostname: url.hostname,
        port: Number(url.port) || 80,
        path: url.pathname,
        method: 'POST',
        headers: {
          'Content-Type': `multipart/form-data; boundary=${boundary}`,
          'Content-Length': String(contentLength),
          Cookie: cookieHeader,
          'X-XSRF-TOKEN': xsrfToken,
        },
      },
      (res) => {
        respondido = true;
        const chunks: Buffer[] = [];
        res.on('data', (c: Buffer) => chunks.push(c));
        res.on('end', () => {
          if (terminado) return;
          terminado = true;
          resolvePromise({
            status: res.statusCode ?? 0,
            body: Buffer.concat(chunks).toString('utf8'),
          });
        });
      }
    );

    req.on('error', (err: NodeJS.ErrnoException) => {
      if (terminado) return;
      if (respondido && (err.code === 'EPIPE' || err.code === 'ECONNRESET')) {
        return;
      }
      terminado = true;
      rejectPromise(err);
    });

    req.write(pre);
    const bloque = Buffer.alloc(1024 * 1024, 0x41);
    let restante = tamanoArchivoBytes;

    const escribirSiguiente = (): void => {
      while (restante > 0 && !respondido && !terminado) {
        const len = Math.min(restante, bloque.length);
        const ok = req.write(len === bloque.length ? bloque : bloque.subarray(0, len));
        restante -= len;
        if (!ok) {
          req.once('drain', escribirSiguiente);
          return;
        }
      }
      if (restante === 0 && !terminado) {
        req.end(post);
      }
    };
    escribirSiguiente();
  });
}

async function asegurarModulo(page: Page, nombre: string, slug: string): Promise<void> {
  await page.goto('/admin/modulos');
  await expect(page.getByRole('heading', { name: 'Módulos' })).toBeVisible();
  const tabla = page.locator('table');
  const yaExiste = (await tabla.count()) > 0 && (await tabla.innerText()).includes(slug);
  if (yaExiste) return;

  await page.locator('#m-nombre').fill(nombre);
  await page.locator('#m-slug').fill(slug);
  await page.locator('#m-visible').check();
  await page.getByRole('button', { name: 'Crear módulo' }).click();
  await expect(page.locator('#error-modulos')).toHaveCount(0);
  await expect(page.locator('table')).toContainText(slug);
}

async function guardarCaptura(page: Page, nombreArchivo: string): Promise<void> {
  if (!SCREENSHOTS_DIR) return;
  mkdirSync(SCREENSHOTS_DIR, { recursive: true });
  await page.screenshot({ path: join(SCREENSHOTS_DIR, nombreArchivo), fullPage: true });
}

test.describe('Fase 3 E2E - Errores por código, flujo editorial, retiro y límites', () => {
  test('CSV Windows-1252 sin confirmar -> auto-selección por codificacion_no_confirmada -> confirmar y subir OK', async ({ browser }) => {
    const { ctx, page } = await nuevoContextoAdmin(browser);
    try {
      await page.goto('/admin/publicaciones/nueva');
      await expect(page.getByRole('heading', { name: 'Nueva publicación' })).toBeVisible();

      // Bytes Windows-1252 inválidos en UTF-8 (0xBA = º, 0xF1 = ñ).
      const csvWin1252 = Buffer.from(
        'dependencia;observacion\r\nTesoreria;Resolucion N\xba 10 - a\xf1o 2026\r\n',
        'latin1'
      );

      await page.locator('#s-archivo').setInputFiles({
        name: 'sintetico-win1252.csv',
        mimeType: 'text/csv',
        buffer: csvWin1252,
      });

      await expect(page.locator('#s-cod')).toHaveValue('');
      await page.getByRole('button', { name: 'Subir archivo' }).click();

      const alertaError = page.locator('#error-publicacion');
      await expect(alertaError).toBeVisible();
      await expect(alertaError).toContainText('parece Windows-1252');

      // Debe auto-seleccionar windows-1252 y mostrar la casilla de confirmación sin marcar.
      await expect(page.locator('#s-cod')).toHaveValue('windows-1252');
      const casillaConf = page.locator('#s-conf');
      await expect(casillaConf).toBeVisible();
      await expect(casillaConf).not.toBeChecked();

      await casillaConf.check();
      await page.getByRole('button', { name: 'Subir archivo' }).click();

      await expect(page.locator('.alerta-ok')).toContainText('sintetico-win1252.csv');
      await expect(page.locator('app-vista-previa-csv-tabla')).toBeVisible();
      await expect(page.locator('input[id^="rev-"]').first()).toBeVisible();
    } finally {
      await ctx.close();
    }
  });

  test('Conflicto 409 (version_desactualizada) conserva el texto escrito al recargar versión vigente', async ({ browser }) => {
    const { ctx, page } = await nuevoContextoAdmin(browser);
    const sufijo = Date.now();
    try {
      await page.goto('/admin/publicaciones/nueva');
      await page.locator('#p-titulo').fill(`Borrador Conflicto ${sufijo}`);
      await page.locator('#p-resumen').fill('Resumen inicial antes de conflicto');
      await page.getByRole('button', { name: 'Guardar borrador' }).click();

      await expect(page).toHaveURL(/\/admin\/publicaciones\/[0-9a-f-]+$/);
      const id = page.url().split('/').pop()!;

      // Actualiza en segundo plano vía API para incrementar tokenConcurrencia y provocar 409 en la UI.
      const xsrf = await obtenerXsrfToken(ctx);
      const detResp = await page.request.get(`/api/admin/publicaciones/${id}`);
      expect(detResp.ok()).toBeTruthy();
      const det = await detResp.json();

      const putResp = await page.request.put(`/api/admin/publicaciones/${id}`, {
        headers: { 'X-XSRF-TOKEN': xsrf },
        data: {
          titulo: `Borrador Conflicto Remoto ${sufijo}`,
          resumen: 'Modificado por otro usuario',
          referencia: null,
          procedencia: null,
          tipoDocumento: null,
          dependencia: null,
          fechaDocumento: null,
          tipoPeriodo: null,
          anioPeriodo: null,
          numeroPeriodo: null,
          modulosIds: det.modulos.map((m: { id: string }) => m.id),
          archivos: [],
          versionEsperada: det.tokenConcurrencia,
        },
      });
      expect(putResp.status()).toBe(200);

      // Edita en la UI con el token viejo y guarda -> debe recibir 409.
      const tituloEscrito = `Titulo Conservado UI ${sufijo}`;
      const resumenEscrito = `Resumen Conservado UI ${sufijo}`;
      await page.locator('#p-titulo').fill(tituloEscrito);
      await page.locator('#p-resumen').fill(resumenEscrito);
      await page.getByRole('button', { name: 'Guardar borrador' }).click();

      const banner = page.locator('#error-publicacion');
      await expect(banner).toBeVisible();
      await expect(banner).toContainText('Recargue la versión vigente sin perder lo que escribió');

      const botonRecargar = page.getByRole('button', { name: /Recargar versión vigente/i });
      await expect(botonRecargar).toBeVisible();
      await botonRecargar.click();

      await expect(page.locator('.alerta-ok')).toContainText(/versión vigente|sigue en el formulario/i);
      await expect(page.locator('#p-titulo')).toHaveValue(tituloEscrito);
      await expect(page.locator('#p-resumen')).toHaveValue(resumenEscrito);

      // Ahora con el token renovado, guardar borrador debe funcionar.
      await page.getByRole('button', { name: 'Guardar borrador' }).click();
      await expect(page.locator('.alerta-ok')).toContainText('Cambios guardados.');
    } finally {
      await ctx.close();
    }
  });

  test('Nueva versión mantiene v1 pública hasta publicar v2, y auditoría registra reemplazada y publicada', async ({ browser }) => {
    const { ctx, page } = await nuevoContextoAdmin(browser);
    const anonCtx = await browser.newContext();
    const anonPage = await anonCtx.newPage();
    const sufijo = Date.now();
    const tituloV1 = `Ficha Versiones V1 ${sufijo}`;
    const tituloV2 = `Ficha Versiones V2 ${sufijo}`;

    try {
      await page.goto('/admin/publicaciones/nueva');
      await page.locator('#p-titulo').fill(tituloV1);
      await page.locator('#p-resumen').fill('Contenido vigente v1');
      await page.getByRole('button', { name: 'Publicar ahora' }).click();
      await expect(page).toHaveURL(/\/admin\/publicaciones\/[0-9a-f-]+$/);
      await expect(page.locator('.estado-ficha')).toContainText('Estado: Publicada');

      const id = page.url().split('/').pop()!;
      const detV1 = await (await page.request.get(`/api/admin/publicaciones/${id}`)).json();
      const slugId: string = detV1.slugId;

      await anonPage.goto(`/publicaciones/${slugId}`);
      await expect(anonPage.getByRole('heading', { level: 1 })).toHaveText(tituloV1);
      await expect(anonPage.locator('main')).toContainText('Contenido vigente v1');

      // Abrir nueva versión (v2 en borrador) y editar sin publicar aún.
      await page.getByRole('button', { name: 'Nueva versión' }).click();
      await expect(page.locator('.estado-ficha')).toContainText('Borrador');
      await expect(page.locator('.estado-ficha')).toContainText('Versión de trabajo 2');
      await expect(page.locator('.estado-ficha')).toContainText('Versión publicada 1');

      await page.locator('#p-titulo').fill(tituloV2);
      await page.locator('#p-resumen').fill('Borrador v2 aún no publicado');
      await page.getByRole('button', { name: 'Guardar borrador' }).click();
      await expect(page.locator('.alerta-ok')).toContainText('Cambios guardados.');

      // El público debe seguir viendo v1 intacta.
      await anonPage.reload();
      await expect(anonPage.getByRole('heading', { level: 1 })).toHaveText(tituloV1);
      await expect(anonPage.locator('main')).toContainText('Contenido vigente v1');
      await expect(anonPage.locator('main')).not.toContainText('Borrador v2 aún no publicado');

      // Publicar v2 y verificar actualización pública + eventos en auditoría.
      await page.getByRole('button', { name: 'Publicar ahora' }).click();
      await expect(page.locator('.alerta-ok')).toContainText('La publicación quedó publicada.');
      await expect(page.locator('.estado-ficha')).toContainText('Versión publicada 2');

      await anonPage.reload();
      await expect(anonPage.getByRole('heading', { level: 1 })).toHaveText(tituloV2);
      await expect(anonPage.locator('main')).toContainText('Borrador v2 aún no publicado');

      await page.goto('/admin/auditoria');
      await expect(page.locator('#error-auditoria')).toHaveCount(0);
      const tablaAuditoria = page.locator('table');
      await expect(tablaAuditoria).toContainText('publicaciones.reemplazada');
      await expect(tablaAuditoria).toContainText('publicaciones.publicada');
    } finally {
      await anonCtx.close();
      await ctx.close();
    }
  });

  test('Archivar (retirar) sin motivo deja ficha pública con aviso de retirada, sin descargas ni motivo', async ({ browser }) => {
    const { ctx, page } = await nuevoContextoAdmin(browser);
    const anonCtx = await browser.newContext();
    const anonPage = await anonCtx.newPage();
    const sufijo = Date.now();
    const titulo = `Ficha Para Retirar ${sufijo}`;

    try {
      await page.goto('/admin/publicaciones/nueva');
      await page.locator('#p-titulo').fill(titulo);
      await page.locator('#s-archivo').setInputFiles({
        name: 'retiro-sintetico.csv',
        mimeType: 'text/csv',
        buffer: Buffer.from('col1;col2\nvalor1;valor2\n', 'utf8'),
      });
      await page.getByRole('button', { name: 'Subir archivo' }).click();
      await expect(page.locator('.alerta-ok')).toContainText('retiro-sintetico.csv');

      await page.getByRole('button', { name: 'Publicar ahora' }).click();
      await expect(page).toHaveURL(/\/admin\/publicaciones\/[0-9a-f-]+$/);
      await expect(page.locator('.estado-ficha')).toContainText('Estado: Publicada');
      const id = page.url().split('/').pop()!;
      const det = await (await page.request.get(`/api/admin/publicaciones/${id}`)).json();

      // Retirar sin motivo (D5/D9).
      await page.getByRole('button', { name: 'Retirar' }).click();
      await expect(page.locator('#t-retiro')).toBeVisible();
      await page.getByRole('button', { name: 'Sí, retirar' }).click();
      await expect(page.locator('.alerta-ok')).toContainText('La publicación fue retirada.');

      await anonPage.goto(`/publicaciones/${det.slugId}`);
      await expect(anonPage.getByRole('heading', { level: 1 })).toHaveText(titulo);
      await expect(anonPage.locator('.alerta-aviso')).toContainText(/retirada/i);
      await expect(anonPage.locator('a[download]')).toHaveCount(0);

      const pubJson = await (await anonPage.request.get(`/api/publico/publicaciones/${det.slugId}`)).json();
      expect(pubJson.estado).toBe('retirada');
      expect(pubJson.archivos).toEqual([]);
      expect(pubJson.motivo).toBeUndefined();
    } finally {
      await anonCtx.close();
      await ctx.close();
    }
  });

  test('Subida >25 MB por Nginx bajo límite 200 MB (201), rechazo >200 MB (413) y persistencia en portal_archivos tras recrear api', async ({ browser }) => {
    test.setTimeout(120_000);
    const { ctx, page } = await nuevoContextoAdmin(browser);
    const anonCtx = await browser.newContext();
    const tituloPersistencia = 'E2E-Persistencia-200MB';
    const archivoGrande =
      NOMINAS_ZIP_PATH && existsSync(NOMINAS_ZIP_PATH)
        ? (() => {
            const pdf = leerPdfOrdenanzaTributariaDelZip(NOMINAS_ZIP_PATH);
            return { ...pdf, mimeType: 'application/pdf' };
          })()
        : (() => {
            const bytes = construirCsvSinteticoDeterminista(TAMANO_SINTETICO_26_MB);
            return { nombreArchivo: 'planilla-26mb.csv', bytes, sha256: sha256Hex(bytes), mimeType: 'text/csv' };
          })();

    try {
      // Si ya existe de una corrida anterior (p.ej. luego de `force-recreate api`), validar descarga intacta primero.
      const prevBusq = await anonCtx.request.get(`/api/publico/publicaciones?tamano=100&q=${encodeURIComponent(tituloPersistencia)}`);
      expect(prevBusq.ok()).toBeTruthy();
      const prevListado = await prevBusq.json();
      const previo = (prevListado.items as Array<{ slugId: string; titulo: string }>).find(
        (x) => x.titulo === tituloPersistencia
      );
      if (previo) {
        const prevDet = await (await anonCtx.request.get(`/api/publico/publicaciones/${previo.slugId}`)).json();
        expect(prevDet.archivos.length).toBeGreaterThan(0);
        const archivoId = prevDet.archivos[0].archivoId;
        const descargaPrev = await anonCtx.request.get(
          `/api/publico/publicaciones/${prevDet.id}/archivos/${archivoId}/descargar`
        );
        expect(descargaPrev.status()).toBe(200);
        const bytesPrev = await descargaPrev.body();
        expect(bytesPrev.length).toBe(archivoGrande.bytes.length);
        expect(sha256Hex(bytesPrev)).toBe(archivoGrande.sha256);
      }

      // 1) >200 MB en API (202 MiB, dentro de 205m Nginx) y >205m en Nginx (206 MiB) -> ambos 413 sin saturar RAM.
      await page.goto('/admin/publicaciones/nueva');
      const xsrf = await obtenerXsrfToken(ctx);
      const cookieHeader = (await ctx.cookies()).map((c) => `${c.name}=${c.value}`).join('; ');

      const respApi413 = await subirMultipartStreamConTamano(
        E2E_BASE_URL,
        cookieHeader,
        xsrf,
        'demasiado-grande-api.csv',
        TAMANO_EXCEDIDO_API_BYTES
      );
      expect(respApi413.status).toBe(413);
      const pd413 = JSON.parse(respApi413.body);
      expect(pd413.codigo ?? pd413.extensions?.codigo).toBe('archivo_demasiado_grande');

      const respNginx413 = await subirMultipartStreamConTamano(
        E2E_BASE_URL,
        cookieHeader,
        xsrf,
        'demasiado-grande-nginx.csv',
        TAMANO_EXCEDIDO_NGINX_BYTES
      );
      expect(respNginx413.status).toBe(413);

      // 2) PDF real de ~39,5 MB (o CSV sintético de 26 MB) por UI + Nginx -> 201 y persistencia en portal_archivos.
      await page.locator('#p-titulo').fill(previo ? `${tituloPersistencia}-${Date.now()}` : tituloPersistencia);
      await page.locator('#s-archivo').setInputFiles({
        name: archivoGrande.nombreArchivo,
        mimeType: archivoGrande.mimeType,
        buffer: archivoGrande.bytes,
      });

      const promesaUpload201 = page.waitForResponse(
        (r) => r.url().includes('/api/admin/archivos') && r.request().method() === 'POST'
      );
      await page.getByRole('button', { name: 'Subir archivo' }).click();
      const resp201 = await promesaUpload201;
      expect(resp201.status()).toBe(201);
      await expect(page.locator('.alerta-ok')).toContainText(archivoGrande.nombreArchivo);

      await page.getByRole('button', { name: 'Publicar ahora' }).click();
      await expect(page).toHaveURL(/\/admin\/publicaciones\/[0-9a-f-]+$/);
      await expect(page.locator('.estado-ficha')).toContainText('Estado: Publicada');
      const id = page.url().split('/').pop()!;
      const det = await (await page.request.get(`/api/admin/publicaciones/${id}`)).json();

      const descarga = await anonCtx.request.get(
        `/api/publico/publicaciones/${det.id}/archivos/${det.archivos[0].archivoId}/descargar`
      );
      expect(descarga.status()).toBe(200);
      const bytesDescargados = await descarga.body();
      expect(bytesDescargados.length).toBe(archivoGrande.bytes.length);
      expect(sha256Hex(bytesDescargados)).toBe(archivoGrande.sha256);
    } finally {
      await anonCtx.close();
      await ctx.close();
    }
  });

  test('WCAG 2.2 AA, teclado (:focus-visible), 360px sin desborde y capturas sintéticas', async ({ browser }) => {
    const { ctx, page } = await nuevoContextoAdmin(browser);
    const anonCtx = await browser.newContext();
    const anonPage = await anonCtx.newPage();
    const sufijo = Date.now();
    const tituloSintetico = `Nómina Sintética Accesibilidad ${sufijo}`;

    try {
      // Prepara una ficha pública sintética con CSV para verificar ficha y captura sin datos reales.
      await page.goto('/admin/publicaciones/nueva');
      await page.locator('#p-titulo').fill(tituloSintetico);
      await page.locator('#p-resumen').fill('Publicación sintética para verificación de accesibilidad WCAG 2.2 AA.');
      await page.locator('#p-tipoper').selectOption('mensual');
      await page.locator('#p-anio').fill('2026');
      await page.locator('#p-numper').fill('3');
      await page.locator('#s-archivo').setInputFiles({
        name: 'nomina-sintetica-wcag.csv',
        mimeType: 'text/csv',
        buffer: Buffer.from('cargo;dependencia;asignacion\nAuxiliar;Secretaria;3000000\nTecnico;Tesoreria;4200000\n', 'utf8'),
      });
      await page.getByRole('button', { name: 'Subir archivo' }).click();
      await expect(page.locator('app-vista-previa-csv-tabla')).toBeVisible();

      // Captura admin en desktop 1280px con vista previa CSV 100% sintética.
      await page.setViewportSize({ width: 1280, height: 800 });
      await guardarCaptura(page, 'admin-publicacion-sintetica.png');

      await page.getByRole('button', { name: 'Publicar ahora' }).click();
      await expect(page).toHaveURL(/\/admin\/publicaciones\/[0-9a-f-]+$/);
      await expect(page.locator('.estado-ficha')).toContainText('Estado: Publicada');
      const id = page.url().split('/').pop()!;
      const det = await (await page.request.get(`/api/admin/publicaciones/${id}`)).json();

      // Captura ficha pública en desktop 1280px con datos 100% sintéticos.
      await anonPage.setViewportSize({ width: 1280, height: 800 });
      await anonPage.goto(`/publicaciones/${det.slugId}`);
      await expect(anonPage.getByRole('heading', { level: 1 })).toHaveText(tituloSintetico);
      await guardarCaptura(anonPage, 'ficha-publica-sintetica.png');

      const verificarPaginaWcag360 = async (p: Page, url: string, capturar?: string): Promise<void> => {
        await p.setViewportSize({ width: 360, height: 800 });
        await p.goto(url);
        await p.waitForLoadState('networkidle');

        if (capturar) {
          await guardarCaptura(p, capturar);
        }

        // 1) Sin scroll horizontal en 360px.
        const sinDesborde = await p.evaluate(() => {
          return {
            scrollWidth: document.documentElement.scrollWidth,
            clientWidth: document.documentElement.clientWidth,
          };
        });
        expect(sinDesborde.scrollWidth, `Desborde horizontal en ${url}`).toBeLessThanOrEqual(sinDesborde.clientWidth);

        // 2) Todos los controles visibles tienen etiqueta accesible asociada (<label for> o aria-label).
        const controlesSinLabel = await p.evaluate(() => {
          const els = Array.from(document.querySelectorAll('input, select, textarea'));
          return els
            .filter((el) => {
              const h = el as HTMLElement;
              return h.offsetParent !== null && (el as HTMLInputElement).type !== 'hidden';
            })
            .filter((el) => {
              const idAttr = el.getAttribute('id');
              const tieneFor = idAttr ? document.querySelector(`label[for="${CSS.escape(idAttr)}"]`) !== null : false;
              const tieneAria = Boolean(el.getAttribute('aria-label') || el.getAttribute('aria-labelledby'));
              return !tieneFor && !tieneAria;
            })
            .map((el) => el.outerHTML.slice(0, 80));
        });
        expect(controlesSinLabel, `Controles sin etiqueta en ${url}`).toEqual([]);

        // 3) Contraste WCAG 2.2 AA (>= 4.5:1 texto normal, >= 3.0:1 texto grande) en elementos visibles.
        const bajosContrastes = await p.evaluate(() => {
          const parseRgb = (css: string): [number, number, number, number] => {
            const m = css.match(/rgba?\((\d+),\s*(\d+),\s*(\d+)(?:,\s*([\d.]+))?\)/);
            if (!m) return [0, 0, 0, 0];
            return [Number(m[1]), Number(m[2]), Number(m[3]), m[4] === undefined ? 1 : Number(m[4])];
          };
          const relLum = (r: number, g: number, b: number): number => {
            const toLin = (c: number) => {
              const s = c / 255;
              return s <= 0.03928 ? s / 12.92 : ((s + 0.055) / 1.055) ** 2.4;
            };
            return 0.2126 * toLin(r) + 0.7152 * toLin(g) + 0.0722 * toLin(b);
          };
          const fondoEfectivo = (el: Element | null): [number, number, number] => {
            let cur: Element | null = el;
            while (cur) {
              const bg = parseRgb(getComputedStyle(cur).backgroundColor);
              if (bg[3] > 0.9) return [bg[0], bg[1], bg[2]];
              cur = cur.parentElement;
            }
            return [255, 255, 255];
          };
          const fallos: string[] = [];
          const selectores = 'h1, h2, h3, p, a, label, button, .btn, .alerta, .ayuda, .error-campo, td, th';
          for (const el of Array.from(document.querySelectorAll(selectores))) {
            const h = el as HTMLElement;
            if (h.offsetParent === null || h.classList.contains('solo-lectores') || h.classList.contains('saltar-contenido')) {
              continue;
            }
            if (!h.innerText.trim()) continue;
            const st = getComputedStyle(h);
            const fg = parseRgb(st.color);
            const bg = fondoEfectivo(h);
            const l1 = relLum(fg[0], fg[1], fg[2]);
            const l2 = relLum(bg[0], bg[1], bg[2]);
            const ratio = (Math.max(l1, l2) + 0.05) / (Math.min(l1, l2) + 0.05);
            const px = parseFloat(st.fontSize);
            const bold = parseInt(st.fontWeight, 10) >= 700;
            const umbral = px >= 24 || (bold && px >= 18.66) ? 3.0 : 4.5;
            if (ratio < umbral) {
              fallos.push(`${el.tagName}.${el.className}: ratio=${ratio.toFixed(2)} < ${umbral}`);
            }
          }
          return fallos;
        });
        expect(bajosContrastes, `Contrastes insuficientes en ${url}`).toEqual([]);

        // 4) Navegación por teclado (Tab) con indicador visible (:focus-visible).
        let focoVisibleEncontrado = false;
        for (let i = 0; i < 6; i++) {
          await p.keyboard.press('Tab');
          const focoOk = await p.evaluate(() => {
            const el = document.activeElement as HTMLElement | null;
            if (!el || el === document.body) return false;
            const st = getComputedStyle(el);
            return st.outlineStyle !== 'none' && parseFloat(st.outlineWidth) >= 2;
          });
          if (focoOk) {
            focoVisibleEncontrado = true;
            break;
          }
        }
        expect(focoVisibleEncontrado, `Falta :focus-visible al tabular en ${url}`).toBeTruthy();
      };

      await verificarPaginaWcag360(anonPage, '/', 'portada-360px.png');
      await verificarPaginaWcag360(anonPage, '/nominas');
      await verificarPaginaWcag360(anonPage, `/publicaciones/${det.slugId}`);
      await verificarPaginaWcag360(page, '/admin/publicaciones/nueva');

      // Verificar role="alert" al provocar error de formulario en /admin/publicaciones/nueva.
      await expect(page.getByRole('button', { name: 'Subir archivo' })).toBeDisabled();
      await page.locator('#s-archivo').setInputFiles({
        name: 'invalido.txt',
        mimeType: 'text/plain',
        buffer: Buffer.from('no permitido', 'utf8'),
      });
      await page.getByRole('button', { name: 'Subir archivo' }).click();
      await expect(page.locator('#error-publicacion[role="alert"]')).toBeVisible();
    } finally {
      await anonCtx.close();
      await ctx.close();
    }
  });
});

test.describe('Fase 3 E2E - Flujo real con ZIP (D1, D2, D8)', () => {
  test('flujo completo con CSV *SICCA*.csv real del ZIP, módulo Personal, búsqueda sin acentos y descarga SHA-256', async ({ browser }) => {
    test.skip(!NOMINAS_ZIP_PATH || !existsSync(NOMINAS_ZIP_PATH), 'Omitido por falta de NOMINAS_ZIP_PATH (D8).');

    const { nombreArchivo, bytes, sha256 } = leerPrimerCsvSiccaDelZip(NOMINAS_ZIP_PATH);
    const { ctx, page } = await nuevoContextoAdmin(browser);
    const anonCtx = await browser.newContext();
    const anonPage = await anonCtx.newPage();
    const sufijo = Date.now();
    const tituloConAcentos = `Nómina Pública Institucional ${sufijo}`;
    const busquedaSinAcentos = `Nomina Publica Institucional ${sufijo}`;

    try {
      // 1) Crear o verificar módulo adicional "Personal".
      await asegurarModulo(page, 'Personal', 'personal');

      // 2) Crear ficha en Nóminas + Personal y subir CSV real en memoria desde la UI.
      await page.goto('/admin/publicaciones/nueva');
      await page.locator('#p-titulo').fill(tituloConAcentos);
      await page.locator('#p-resumen').fill('Planilla institucional cargada desde archivo público.');
      await page.locator('#p-tipoper').selectOption('mensual');
      await page.locator('#p-anio').fill('2025');
      await page.locator('#p-numper').fill('7');

      await expect(page.getByLabel('Nóminas', { exact: true })).toBeChecked();
      await page.getByLabel('Personal', { exact: true }).check();

      await page.locator('#s-archivo').setInputFiles({
        name: nombreArchivo,
        mimeType: 'text/csv',
        buffer: bytes,
      });
      await page.getByRole('button', { name: 'Subir archivo' }).click();

      const alertaOk = page.locator('.alerta-ok');
      const casillaConf = page.locator('#s-conf');
      await expect(alertaOk.or(casillaConf)).toBeVisible();

      if (await casillaConf.isVisible()) {
        await expect(page.locator('#error-publicacion')).toBeVisible();
        await expect(page.locator('#s-cod')).toHaveValue('windows-1252');
        await casillaConf.check();
        await page.getByRole('button', { name: 'Subir archivo' }).click();
      }

      await expect(alertaOk).toContainText(nombreArchivo);
      await expect(page.locator('app-vista-previa-csv-tabla')).toBeVisible();

      const casillaRev = page.locator('input[id^="rev-"]').first();
      if (await casillaRev.isVisible()) {
        await casillaRev.check();
      }

      // 3) Publicar con el mismo usuario admin (D1, D2).
      await page.getByRole('button', { name: 'Publicar ahora' }).click();
      await expect(page).toHaveURL(/\/admin\/publicaciones\/[0-9a-f-]+$/);
      await expect(page.locator('.estado-ficha')).toContainText('Estado: Publicada');

      // 4) Buscar sin acentos en el portal público y verificar en Nóminas y Personal.
      await anonPage.goto('/');
      await anonPage.locator('#buscar-portada').fill(busquedaSinAcentos);
      await anonPage.getByRole('button', { name: 'Buscar', exact: true }).click();
      // El buscador de la portada lleva al índice de transparencia con el texto en la URL.
      await expect(anonPage).toHaveURL(/\/transparencia\?(?:.*&)?q=/);
      await expect(anonPage.getByRole('link', { name: tituloConAcentos })).toBeVisible();
      // Filtros del índice (Año, Mes, Sección, Tipo) dentro del panel Filtros, y ya no "Número de período".
      await anonPage.getByRole('button', { name: /^Filtros/ }).click();
      for (const etiqueta of ['Año', 'Mes', 'Sección', 'Tipo de documento']) {
        await expect(anonPage.getByLabel(etiqueta, { exact: true })).toBeVisible();
      }
      await expect(anonPage.getByLabel('Número de período')).toHaveCount(0);
      await anonPage.keyboard.press('Escape');
      // La lista se agrupa por año: el período 2025 tiene su encabezado.
      await expect(anonPage.getByRole('heading', { level: 2, name: '2025' })).toBeVisible();

      await anonPage.goto('/transparencia/personal');
      await anonPage.locator('#f-q').fill(busquedaSinAcentos);
      await anonPage.getByRole('button', { name: 'Buscar', exact: true }).click();
      const enlacePersonal = anonPage.getByRole('link', { name: tituloConAcentos });
      await expect(enlacePersonal).toBeVisible();
      // En una sección fija no hay filtro Sección, pero sí Año, Mes y Tipo (dentro del panel Filtros).
      await anonPage.getByRole('button', { name: /^Filtros/ }).click();
      await expect(anonPage.getByLabel('Sección', { exact: true })).toHaveCount(0);
      // En la página de una categoría, Año y Tipo son accesos directos (grupos de botones con aria-pressed) y Mes sigue siendo lista.
      await expect(anonPage.getByRole('group', { name: 'Año', exact: true })).toBeVisible();
      await expect(anonPage.getByLabel('Mes', { exact: true })).toBeVisible();
      // Esta nómina no informa tipo: el acceso "Tipo de documento" solo aparece si hay tipos, y la tabla lo dice.
      await expect(anonPage.getByRole('group', { name: 'Tipo de documento', exact: true })).toHaveCount(0);
      await expect(anonPage.getByText('Sin tipo informado')).toHaveCount(0);
      await anonPage.keyboard.press('Escape');

      // 5) Entrar a la ficha pública, descargar por Nginx y verificar SHA-256 idéntico byte a byte.
      await enlacePersonal.click();
      await expect(anonPage.getByRole('heading', { level: 1 })).toHaveText(tituloConAcentos);
      const enlaceDescarga = anonPage.locator('a[download]').first();
      await expect(enlaceDescarga).toBeVisible();
      const href = await enlaceDescarga.getAttribute('href');
      expect(href).toBeTruthy();

      const respDescarga = await anonPage.request.get(href!);
      expect(respDescarga.status()).toBe(200);
      expect(respDescarga.headers()['content-disposition'] ?? '').toContain('attachment');
      expect(respDescarga.headers()['x-content-type-options'] ?? '').toContain('nosniff');
      const descargado = await respDescarga.body();
      expect(descargado.length).toBe(bytes.length);
      expect(sha256Hex(descargado)).toBe(sha256);
    } finally {
      await anonCtx.close();
      await ctx.close();
    }
  });
});
