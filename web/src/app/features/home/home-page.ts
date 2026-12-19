import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { PortadaContacto } from './portada-contacto';
import { PortadaNoticias } from './portada-noticias';
import { PortadaTransparencia } from './portada-transparencia';

interface Acceso {
  texto: string;
  ruta: string;
}

/**
 * Portada: foto con título y buscador, accesos a las secciones como lista simple, noticias, últimos documentos y contacto.
 * Cada bloque carga sus datos por su cuenta: si uno falla, los demás siguen.
 */
@Component({
  selector: 'app-home-page',
  imports: [RouterLink, ReactiveFormsModule, PortadaNoticias, PortadaTransparencia, PortadaContacto],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; }
    /* La foto va detrás (z-index negativo) para no tapar el buscador ni los enlaces. */
    .hero { position: relative; isolation: isolate; color: #fff; background: var(--color-profundo); overflow: hidden; }
    .hero picture, .hero img { position: absolute; inset: 0; width: 100%; height: 100%; }
    .hero picture { z-index: -2; }
    .hero img { object-fit: cover; object-position: 60% 50%; z-index: -2; }
    .velo { position: absolute; inset: 0; z-index: -1; background: rgba(20, 61, 47, .84); }
    .hero-interior { max-width: var(--ancho-publico); margin: 0 auto; padding: var(--sp-7) var(--margen-pagina) var(--sp-7); }
    .hero h1 { color: #fff; max-width: 36rem; margin: 0 0 var(--sp-4); }
    .frase { font-size: 1.125rem; max-width: 34rem; margin: 0 0 var(--sp-5); }
    form { max-width: 38rem; }
    form label { display: block; color: #fff; margin-bottom: var(--sp-2); }
    .fila { display: flex; gap: var(--sp-2); }
    .fila input { flex: 1; min-width: 0; border-color: #fff; }
    .fila .btn { background: #fff; border-color: #fff; color: var(--color-profundo); }
    .fila .btn:hover { background: var(--color-arena); border-color: var(--color-arena); }
    .hero :focus-visible { outline-color: var(--color-arena); }
    .rapidos { list-style: none; display: flex; flex-wrap: wrap; gap: 0 var(--sp-5); margin: var(--sp-4) 0 0; padding: 0; }
    .rapidos a { display: inline-flex; align-items: center; min-height: var(--alto-toque); color: #fff; font-weight: 600; text-decoration: underline; text-underline-offset: 4px; }
    .rapidos a:hover { color: var(--color-arena); }

    .accesos-zona { max-width: var(--ancho-publico); margin: 0 auto; padding: 0 var(--margen-pagina); }
    .accesos { list-style: none; margin: 0; padding: 0; }
    .accesos li { border-bottom: 1px solid var(--color-borde-suave); }
    .accesos a { display: flex; align-items: center; min-height: 3.5rem; color: var(--color-profundo); font-size: 1.125rem; font-weight: 600; text-decoration: none; }
    .accesos a:hover { text-decoration: underline; text-underline-offset: 4px; }

    .bloque { max-width: var(--ancho-publico); margin: 0 auto; padding: var(--sp-7) var(--margen-pagina) 0; }
    :host app-portada-contacto { padding-bottom: var(--sp-8); }

    @media (min-width: 45rem) {
      .hero-interior { padding-top: var(--sp-8); padding-bottom: var(--sp-8); }
      .accesos { display: flex; border-bottom: 1px solid var(--color-borde-suave); }
      .accesos li { flex: 1 1 0; border-bottom: 0; }
      .accesos a { min-height: 4rem; }
    }
    @media (max-width: 40rem) {
      .fila { flex-direction: column; }
      .velo { background: rgba(20, 61, 47, .88); }
    }
  `,
  template: `
    <main id="contenido" tabindex="-1">
      <section class="hero" aria-labelledby="t-portada">
        <picture>
          <source media="(max-width: 40rem)" srcset="/imagenes/portada-movil-720.webp" />
          <img
            src="/imagenes/portada-1280.webp"
            srcset="/imagenes/portada-1280.webp 1280w, /imagenes/portada-1600.webp 1600w"
            sizes="100vw"
            alt=""
            width="1600"
            height="719"
            fetchpriority="high"
          />
        </picture>
        <div class="velo"></div>
        <div class="hero-interior">
          <h1 id="t-portada" class="titulo-portada">Una ciudad que crece. Un municipio cerca de vos.</h1>
          <p class="frase">Encontrá noticias y la información pública de la Municipalidad de Puerto Adela.</p>
          <form [formGroup]="form" (ngSubmit)="buscar()" role="search" aria-label="Buscar en el portal">
            <label for="buscar-portada">Buscar en el portal</label>
            <div class="fila">
              <input id="buscar-portada" type="search" formControlName="q" autocomplete="off" />
              <button type="submit" class="btn">Buscar</button>
            </div>
          </form>
          <ul class="rapidos" aria-label="Enlaces rápidos">
            @for (r of rapidos; track r.ruta) {
              <li><a [routerLink]="r.ruta">{{ r.texto }}</a></li>
            }
          </ul>
        </div>
      </section>

      <nav class="accesos-zona" aria-label="Accesos principales">
        <ul class="accesos">
          @for (a of accesos; track a.ruta) {
            <li><a [routerLink]="a.ruta">{{ a.texto }}</a></li>
          }
        </ul>
      </nav>

      <div class="bloque"><app-portada-noticias /></div>
      <div class="bloque"><app-portada-transparencia /></div>
      <div class="bloque"><app-portada-contacto /></div>
    </main>
  `,
})
export class HomePage {
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder).nonNullable;

  protected readonly form = this.fb.group({ q: '' });

  protected readonly accesos: Acceso[] = [
    { texto: 'Servicios', ruta: '/servicios' },
    { texto: 'Transparencia', ruta: '/transparencia' },
    { texto: 'Autoridades', ruta: '/autoridades' },
    { texto: 'La ciudad', ruta: '/ciudad' },
    { texto: 'Contacto', ruta: '/contacto' },
  ];

  protected readonly rapidos = [
    { texto: 'Nóminas', ruta: '/nominas' },
    { texto: 'Presupuesto', ruta: '/transparencia/ordenanzas-y-presupuesto' },
    { texto: 'Rendición de cuentas', ruta: '/transparencia/rendicion-de-cuentas-cgr' },
    { texto: 'Noticias', ruta: '/noticias' },
  ];

  protected buscar(): void {
    const q = this.form.getRawValue().q.trim();
    void this.router.navigate(['/transparencia'], { queryParams: q ? { q } : {} });
  }
}
