import { expect, test } from '@playwright/test';

/** Regresión: la foto de la portada no debe tapar el buscador ni los botones rápidos. No requiere sesión de administración. */
test.describe('Sitio público - portada: la foto no tapa los controles', () => {
  const RAPIDOS = [
    ['Nóminas', '/nominas'],
    ['Presupuesto', '/transparencia/ordenanzas-y-presupuesto'],
    ['Rendición de cuentas', '/transparencia/rendicion-de-cuentas-cgr'],
    ['Noticias', '/noticias'],
  ] as const;

  for (const [nombre, ancho, alto] of [['escritorio', 1280, 800], ['móvil', 360, 800]] as const) {
    test(`el buscador recibe texto y los botones rápidos navegan con clics reales (${nombre})`, async ({ browser }) => {
      const ctx = await browser.newContext({ viewport: { width: ancho, height: alto } });
      try {
        const page = await ctx.newPage();
        await page.goto('/');
        await page.waitForLoadState('networkidle');
        const hero = page.locator('section.hero');
        const buscador = hero.locator('#buscar-portada');
        await buscador.click();
        await buscador.fill('presupuesto 2026');
        await expect(buscador).toHaveValue('presupuesto 2026');
        await hero.getByRole('button', { name: 'Buscar' }).click();
        await expect(page).toHaveURL(/\/transparencia\?q=presupuesto(\+|%20)2026/);

        for (const [texto, ruta] of RAPIDOS) {
          await page.goto('/');
          await page.waitForLoadState('networkidle');
          await hero.locator('.rapidos').getByRole('link', { name: texto, exact: true }).click();
          await expect(page).toHaveURL(new RegExp(`${ruta.replace(/\//g, '\\/')}(\\?.*)?$`));
        }
      } finally {
        await ctx.close();
      }
    });
  }
});
