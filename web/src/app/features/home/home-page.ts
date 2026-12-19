import { ChangeDetectionStrategy, Component, ElementRef, afterNextRender, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { PortadaAccesos } from './portada-accesos';
import { FollajeViento } from './follaje-viento';
import { PortadaBandera } from './portada-bandera';
import { PortadaContacto } from './portada-contacto';
import { PortadaNoticias } from './portada-noticias';
import { PortadaRedes } from './portada-redes';
import { PortadaTransparencia } from './portada-transparencia';

/**
 * Portada: escena con foto, bandera de tela, título, buscador y accesos, noticias, redes sociales, últimos documentos y contacto.
 * Cada bloque carga sus datos por su cuenta: si uno falla, los demás siguen.
 */
@Component({
  selector: 'app-home-page',
  imports: [ReactiveFormsModule, PortadaAccesos, PortadaBandera, FollajeViento, PortadaNoticias, PortadaRedes, PortadaTransparencia, PortadaContacto],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; }
    .hero { display: grid; grid-template-rows: 1fr auto; color: #fff; background: var(--color-profundo); }
    @media (max-width: 39.99rem) { .hero { min-height: calc(100svh - 5rem); } }
    .escena { position: relative; isolation: isolate; overflow: hidden; display: flex; align-items: flex-start; padding-top: 15.5rem; --banda-foto: 15.5rem; }
    .escena picture, .escena img { position: absolute; inset: 0; width: 100%; height: 100%; z-index: -3; }
    /* Miniatura borrosa (120 B) mientras llega la foto; la foto aparece con un fundido corto y sin cambiar de tamaño. */
    .escena picture { background: var(--color-profundo) url(data:image/webp;base64,UklGRoIAAABXRUJQVlA4IHYAAACQBACdASoYABgAPxFus1AsJiSisBgMAYAiCWQArDMhiLX7b9tRYw5DPdxo1gAA/XWrQ9k4s8EZ4J88m4qMVujYRRr7hYNEtenFJdelBbzfjhojDoJtl5PSzzrWVke10/kR7DnwJ5WPh59HZyBT/DQZD0ktAAAA) 50% 0 / cover no-repeat; }
    .escena img { opacity: 0; }
    .escena.lista img { opacity: 1; transition: opacity 320ms ease-out; }
    @media (prefers-reduced-motion: reduce) { .escena.lista img { transition: none; } }
    @media (min-width: 40.01rem) { .escena picture { background-image: url(data:image/webp;base64,UklGRnAAAABXRUJQVlA4IGQAAACwAwCdASogAA4APxF2sVAsJ6SisAgBgCIJbACdAF86uu2nfvmQAAD+51b/hV3H5Em27deb6thGkUYWd+eh/Ne2AwYYL9tGdibGhwsu8xzlMvUw5DWOI4wkZI9XaYsqyuAgAAAA); background-position: 60% 30%; } }
    @media (min-width: 60rem) { .escena picture { background-position: 60% 45%; } }
    .escena img { object-fit: cover; object-position: 50% 0; filter: saturate(1) contrast(1.05) brightness(1.02); }
    .gradacion { position: absolute; inset: 0; z-index: -2; background: linear-gradient(180deg, rgb(31 26 25 / 0) 0, rgb(31 26 25 / .2) 18%, var(--color-profundo) 40%); }
    .contenido { position: relative; z-index: 2; width: 100%; max-width: var(--ancho-publico); margin: 0 auto; padding: 0 var(--margen-pagina) var(--sp-6); }
    .hero h1 { margin: 0; color: #fff; font-size: min(13vw, 3.75rem); font-weight: 800; line-height: .95; letter-spacing: -.04em; }
    .hero h1 span { display: inline-block; }
    .lema { margin: var(--sp-4) 0 0; max-width: 28rem; font-size: 1.375rem; font-weight: 500; line-height: 1.25; text-wrap: balance; }
    .lema span { display: inline-block; }
    .frase { margin: var(--sp-3) 0 var(--sp-5); max-width: 34rem; font-size: 1rem; color: rgb(255 255 255 / .85); text-wrap: pretty; }
    form { max-width: 36rem; }
    form label { display: block; margin-bottom: var(--sp-2); font-size: var(--fs-chico); font-weight: 600; letter-spacing: .02em; color: rgb(255 255 255 / .92); }
    .pieza { display: flex; align-items: center; gap: var(--sp-2); height: 3.75rem; padding: 0 .3125rem 0 var(--sp-4); background: #fff; border-radius: var(--radio); }
    .pieza:focus-within { outline: 3px solid #fff; outline-offset: 2px; box-shadow: inset 0 0 0 2px var(--color-primario); }
    .lupa { width: 1.375rem; height: 1.375rem; flex: none; fill: none; stroke: var(--color-texto-suave); stroke-width: 1.75; stroke-linecap: round; }
    .pieza input[type='search'] { flex: 1; min-width: 0; height: 100%; min-height: 0; padding: 0; font-size: 1rem; color: var(--color-texto); background: transparent; border: 0; outline: 0; }
    .pieza input[type='search']::placeholder { color: var(--color-texto-suave); opacity: 1; }
    .pieza .btn { height: 3.125rem; min-height: 0; padding: 0 var(--sp-5); border: 0; border-radius: 4px; background: var(--color-primario); color: #fff; }
    .pieza .btn:hover { background: var(--color-primario-hover); }
    .hero :focus-visible { outline-color: #fff; }
    @media (min-width: 40rem) and (max-width: 59.99rem) { .escena { padding-top: 26rem; --banda-foto: 26rem; } .escena img { object-position: 60% 30%; } .gradacion { background: linear-gradient(180deg, rgb(31 26 25 / 0) 0, rgb(31 26 25 / .15) 40%, var(--color-profundo) 62%); } .contenido { padding-bottom: var(--sp-7); } }
    @media (max-width: 30rem) { .pieza { padding-left: var(--sp-3); gap: var(--sp-1); } .pieza .btn { padding: 0 var(--sp-3); } }

    /* Escritorio: título y buscador a la izquierda, la tela entra por la derecha y la base lleva los accesos. */
    @media (min-width: 60rem) {
      .hero { height: clamp(36rem, calc(100svh - 5.6rem), 50rem); min-height: 0; }
      .escena { align-items: center; padding-top: 0; }
      .escena img { object-position: 60% 45%; filter: saturate(1) contrast(1.05) brightness(1.02); }
      .gradacion { background: linear-gradient(180deg, rgb(31 26 25 / 0) 78%, var(--color-profundo) 100%), linear-gradient(90deg, rgb(31 26 25 / .92) 0, rgb(31 26 25 / .55) 45%, rgb(31 26 25 / .05) 70%, rgb(31 26 25 / 0) 100%); }
      .contenido { padding-bottom: var(--sp-5); }
      .hero h1 { font-size: clamp(3.25rem, 8.2vw, 7rem); font-weight: 750; line-height: .92; }
      .hero h1 span { display: block; }
      .lema { margin-top: var(--sp-5); font-size: 1.5rem; max-width: 30rem; }
      .frase { margin-bottom: var(--sp-6); }
    }
    @media (prefers-reduced-motion: no-preference) {
      .contenido > * { animation: entrada .6s cubic-bezier(.2, .7, .2, 1) both; }
      .lema { animation-delay: 80ms; }
      .frase { animation-delay: 160ms; }
      form { animation-delay: 240ms; }
      .pieza .btn { transition: background-color 180ms ease; }
    }
    @keyframes entrada { from { opacity: 0; transform: translateY(12px); } }

    .bloque { max-width: var(--ancho-publico); margin: 0 auto; padding: var(--sp-8) var(--margen-pagina) 0; }
    :host app-portada-contacto { padding-bottom: var(--sp-8); }
  `,
  template: `
    <main id="contenido" tabindex="-1">
      <section class="hero" aria-labelledby="t-portada">
        <div class="escena" [class.lista]="fotoLista()">
          <picture>
            <source media="(max-width: 40rem)" type="image/avif" srcset="/imagenes/portada-movil-480-f71a66bc.avif 480w, /imagenes/portada-movil-720-6eb10355.avif 720w" sizes="100vw" />
            <source media="(max-width: 40rem)" srcset="/imagenes/portada-movil-480-19b67d50.webp 480w, /imagenes/portada-movil-720-8ef90b64.webp 720w" sizes="100vw" />
            <source type="image/avif" srcset="/imagenes/portada-960-7ece0475.avif 960w, /imagenes/portada-1280-8e5c60b1.avif 1280w, /imagenes/portada-1600-a8f64708.avif 1600w" sizes="100vw" />
            <img
              src="/imagenes/portada-1280-d03f309a.webp"
              srcset="/imagenes/portada-960-49356bd3.webp 960w, /imagenes/portada-1280-d03f309a.webp 1280w, /imagenes/portada-1600-c28413e4.webp 1600w"
              sizes="100vw"
              alt=""
              width="1600"
              height="719"
              fetchpriority="high"
              (load)="fotoLista.set(true)"
              (error)="fotoLista.set(true)"
            />
          </picture>
          <app-follaje-viento />
          <div class="gradacion" aria-hidden="true"></div>
          <app-portada-bandera />
          <div class="contenido">
            <h1 id="t-portada"><span>Puerto</span>&ngsp;<span>Adela</span></h1>
            <p class="lema"><span>Una ciudad que crece.</span>&ngsp;<span>Un municipio cerca de vos.</span></p>
            <p class="frase">Encontrá noticias y la información pública de la Municipalidad de Puerto Adela.</p>
            <form [formGroup]="form" (ngSubmit)="buscar()" role="search" aria-label="Buscar en el portal">
              <label for="buscar-portada">Buscar en el portal</label>
              <div class="pieza">
                <svg class="lupa" viewBox="0 0 24 24" aria-hidden="true" focusable="false"><circle cx="11" cy="11" r="6.5" /><path d="m16 16 4.5 4.5" /></svg>
                <input id="buscar-portada" type="search" formControlName="q" autocomplete="off" placeholder="Ej.: presupuesto 2026" />
                <button type="submit" class="btn">Buscar</button>
              </div>
            </form>
          </div>
        </div>
        <app-portada-accesos />
      </section>

      <div class="bloque"><app-portada-noticias /></div>
      <div class="bloque"><app-portada-redes /></div>
      <div class="bloque"><app-portada-transparencia /></div>
      <div class="bloque"><app-portada-contacto /></div>
    </main>
  `,
})
export class HomePage {
  /** La foto de la portada ya se pintó (o falló): dispara el fundido y habilita la carga de la bandera. */
  protected readonly fotoLista = signal(false);
  private readonly anfitrion = inject<ElementRef<HTMLElement>>(ElementRef);

  constructor() {
    // La foto puede llegar de caché antes de que Angular enganche (load).
    afterNextRender(() => {
      const img = this.anfitrion.nativeElement.querySelector<HTMLImageElement>('.escena img');
      if (img?.complete && img.naturalWidth > 0) this.fotoLista.set(true);
    });
  }

  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder).nonNullable;

  protected readonly form = this.fb.group({ q: '' });

  protected buscar(): void {
    const q = this.form.getRawValue().q.trim();
    void this.router.navigate(['/transparencia'], { queryParams: q ? { q } : {} });
  }
}
