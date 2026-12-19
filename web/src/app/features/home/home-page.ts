import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { IconoSitio } from '../../shared/ui/icono-sitio';
import { NombreIconoSitio } from '../../shared/ui/iconos-sitio';
import { PortadaAutoridades } from './portada-autoridades';
import { PortadaCiudad } from './portada-ciudad';
import { PortadaContacto } from './portada-contacto';
import { PortadaNoticias } from './portada-noticias';
import { PortadaServicios } from './portada-servicios';
import { PortadaTransparencia } from './portada-transparencia';

interface Acceso {
  texto: string;
  ruta: string;
  icono: NombreIconoSitio;
}

/**
 * Portada: foto con velo verde y buscador, cuatro accesos solapados, servicios, noticias, bloque de transparencia, autoridades, franja de la ciudad y cierre de contacto.
 * Cada bloque carga sus datos por su cuenta: si uno falla, los demás siguen.
 */
@Component({
  selector: 'app-home-page',
  imports: [RouterLink, ReactiveFormsModule, IconoSitio, PortadaServicios, PortadaAutoridades, PortadaNoticias, PortadaTransparencia, PortadaCiudad, PortadaContacto],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; }
    .hero { position: relative; isolation: isolate; color: #fff; background: var(--color-profundo); overflow: hidden; }
    .hero picture, .hero img { position: absolute; inset: 0; width: 100%; height: 100%; }
    .hero picture { z-index: -2; }
    .hero img { object-fit: cover; object-position: 60% 50%; z-index: -2; }
    .velo { position: absolute; inset: 0; z-index: -1; background: linear-gradient(90deg, rgba(20, 61, 47, .93) 0%, rgba(20, 61, 47, .86) 45%, rgba(20, 61, 47, .55) 100%); }
    .hero-interior { max-width: var(--ancho-publico); margin: 0 auto; padding: 4.5rem var(--espacio) 8rem; }
    .hero h1 { color: #fff; max-width: 34rem; margin: 0 0 1rem; }
    .frase { font-size: 1.15rem; max-width: 34rem; margin: 0 0 1.75rem; }
    form { max-width: 38rem; }
    form label { color: #fff; }
    .fila { display: flex; gap: .5rem; }
    .fila input { flex: 1; min-width: 0; border-color: #fff; }
    .fila .btn { background: var(--color-arena); border-color: var(--color-arena); color: var(--color-profundo); }
    .fila .btn:hover { background: #fff; border-color: #fff; }
    .hero :focus-visible { outline-color: var(--color-arena); }
    .rapidos { list-style: none; display: flex; flex-wrap: wrap; gap: .5rem; margin: 1.25rem 0 0; padding: 0; }
    .rapidos a { display: inline-flex; align-items: center; min-height: 2.75rem; padding: 0 1rem; color: #fff; font-weight: 600; text-decoration: none; border: 2px solid rgba(255, 255, 255, .7); border-radius: 999px; }
    .rapidos a:hover { background: rgba(255, 255, 255, .14); border-color: #fff; }
    .accesos-zona { max-width: var(--ancho-publico); margin: -4.75rem auto 0; padding: 0 var(--espacio); position: relative; }
    .accesos { list-style: none; margin: 0; padding: 0; display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 1rem; }
    .accesos a { display: flex; flex-direction: column; justify-content: space-between; gap: 1.25rem; min-height: 8.5rem; height: 100%; padding: 1.1rem 1.1rem 1rem; background: #fff; color: var(--color-profundo); text-decoration: none; border: 1px solid var(--color-borde-suave); border-radius: var(--radio); box-shadow: 0 10px 24px rgba(20, 61, 47, .16); }
    .accesos a:hover { border-color: var(--color-primario); box-shadow: 0 10px 24px rgba(20, 61, 47, .26); }
    .accesos .nombre { display: flex; align-items: center; justify-content: space-between; gap: .5rem; font-size: 1.15rem; font-weight: 700; }
    .accesos .icono-grande { width: 2.75rem; height: 2.75rem; display: inline-flex; align-items: center; justify-content: center; background: var(--color-superficie); border-radius: 50%; color: var(--color-primario); }
    .bloque { max-width: var(--ancho-publico); margin: 0 auto; padding: 3.5rem var(--espacio) 3rem; }
    @media (max-width: 56rem) { .accesos { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
    @media (max-width: 40rem) {
      .hero-interior { padding: 2.5rem var(--espacio) 6.5rem; }
      .velo { background: rgba(20, 61, 47, .88); }
      .fila { flex-direction: column; }
      .accesos { gap: .75rem; }
      .accesos a { min-height: 7rem; padding: .85rem; gap: .75rem; }
      .accesos .nombre { font-size: 1rem; }
      .bloque { padding-top: 2.5rem; }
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
            <li>
              <a [routerLink]="a.ruta">
                <span class="icono-grande"><app-icono-sitio [nombre]="a.icono" /></span>
                <span class="nombre">{{ a.texto }} <app-icono-sitio nombre="flecha" /></span>
              </a>
            </li>
          }
        </ul>
      </nav>

      <div class="bloque"><app-portada-servicios /></div>

      <div class="bloque"><app-portada-noticias /></div>
      <app-portada-transparencia />
      <div class="bloque"><app-portada-autoridades /></div>
      <app-portada-ciudad />
      <app-portada-contacto />
    </main>
  `,
})
export class HomePage {
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder).nonNullable;

  protected readonly form = this.fb.group({ q: '' });

  protected readonly accesos: Acceso[] = [
    { texto: 'Servicios', ruta: '/servicios', icono: 'servicios' },
    { texto: 'Transparencia', ruta: '/transparencia', icono: 'transparencia' },
    { texto: 'Autoridades', ruta: '/autoridades', icono: 'autoridades' },
    { texto: 'Contacto', ruta: '/contacto', icono: 'contacto' },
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
