import { expect, test } from '@playwright/test';
import { existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, resolve } from 'node:path';
import { generarCodigoTotp } from './totp';

const ADMIN_EMAIL = process.env.ADMIN_EMAIL ?? 'admin@puertoadela.gov.py';
const ADMIN_PASSWORD = process.env.ADMIN_PASSWORD;
if (!ADMIN_PASSWORD) {
  throw new Error('Defina ADMIN_PASSWORD en el entorno antes de ejecutar los tests E2E.');
}
const RUTA_SECRETO_ADMIN = resolve(__dirname, '.admin-totp');

function guardarSecretoAdmin(secreto: string): void {
  mkdirSync(dirname(RUTA_SECRETO_ADMIN), { recursive: true });
  writeFileSync(RUTA_SECRETO_ADMIN, secreto.trim(), 'utf8');
}

function leerSecretoAdmin(): string {
  if (!existsSync(RUTA_SECRETO_ADMIN)) {
    throw new Error(
      `El admin ya tiene MFA activo pero no existe ${RUTA_SECRETO_ADMIN}.`
    );
  }
  return readFileSync(RUTA_SECRETO_ADMIN, 'utf8').trim();
}

test('flujo crítico admin: login, MFA TOTP, alta de usuario y auditoría', async ({ page }) => {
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

    // Cerrar sesión y validar re-login con MFA activo
    await page.context().clearCookies();
    await page.goto('/admin/ingresar');
    await page.locator('#email').fill(ADMIN_EMAIL);
    await page.locator('#password').fill(ADMIN_PASSWORD);
    await page.getByRole('button', { name: 'Ingresar' }).click();

    await expect(campoMfaLogin).toBeVisible();
    const codigoRelogin = await generarCodigoTotp(secreto);
    await campoMfaLogin.fill(codigoRelogin);
    await page.getByRole('button', { name: 'Verificar código' }).click();
    await expect(page).toHaveURL(/\/admin$/);
  } else {
    const secreto = leerSecretoAdmin();
    const codigo = await generarCodigoTotp(secreto);
    await campoMfaLogin.fill(codigo);
    await page.getByRole('button', { name: 'Verificar código' }).click();
    await expect(page).toHaveURL(/\/admin$/);
  }

  // Alta de usuario en /admin/usuarios
  await page.goto('/admin/usuarios');
  const emailNuevo = `e2e.${Date.now()}@puertoadela.gov.py`;

  await page.locator('#nombre').fill('Usuario E2E Playwright');
  await page.locator('#nuevo-email').fill(emailNuevo);
  await page.locator('#nuevo-password').fill('ClaveSeguraE2E-2026!');
  await page.locator('fieldset input[type="checkbox"]').first().check();
  await page.getByRole('button', { name: 'Crear usuario' }).click();

  await expect(page.locator('#error-usuarios')).toHaveCount(0);
  await expect(page.locator('table')).toContainText(emailNuevo);

  // Visualización de auditoría en /admin/auditoria
  await page.goto('/admin/auditoria');
  await expect(page.locator('#error-auditoria')).toHaveCount(0);
  await expect(page.locator('table tbody tr').first()).toBeVisible();
});
