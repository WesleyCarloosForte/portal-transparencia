import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { LayoutPublico } from './layout-publico';

@Component({ template: '<main id="contenido" tabindex="-1">Contenido de prueba</main>' })
class Pagina {}

describe('LayoutPublico', () => {
  it('envuelve la ruta con cabecera, contenido y pie, también en la 404', async () => {
    TestBed.configureTestingModule({
      providers: [provideRouter([{ path: '', component: LayoutPublico, children: [{ path: '', component: Pagina }, { path: '**', component: Pagina }] }])],
    });
    const harness = await RouterTestingHarness.create('/');
    for (const url of ['/', '/no-existe']) {
      await TestBed.inject(Router).navigateByUrl(url);
      harness.detectChanges();
      const el = harness.routeNativeElement!.ownerDocument.body;
      expect(el.querySelector('header')).not.toBeNull();
      expect(el.querySelectorAll('main#contenido').length).toBe(1);
      const pie = el.querySelector('footer')!;
      expect(pie.textContent).toContain('Canindeyú, República del Paraguay');
      expect(pie.querySelector('a[href="https://informacionpublica.paraguay.gov.py/"]')).not.toBeNull();
      expect(pie.querySelector('a[href="/admin/ingresar"]')?.textContent).toContain('Acceso del personal autorizado');
    }
  });
});
