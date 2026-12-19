import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PublicoService } from '../../features/publico/publico.service';
import { PublicacionPublicaResumen } from '../models/publicacion-publica-resumen';
import { fechaDocumentoTexto } from '../util/fecha-documento';
import { primeraFoto } from '../util/foto-publicacion';

/**
 * Noticia: foto (primer archivo de imagen), fecha original del documento y título original. Dos formas: `destacada`
 * (foto grande y título grande) y la nota común (en móvil, fila con foto chica a la derecha; en PC, foto arriba).
 * Toda la tarjeta es el enlace. Sin foto, o si la foto no carga, queda solo el texto; nunca se muestra una imagen inventada.
 */
@Component({
  selector: 'app-tarjeta-noticia',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; min-width: 0; }
    article { position: relative; display: flex; gap: var(--sp-4); align-items: flex-start; justify-content: space-between; padding: var(--sp-4) 0; min-height: 4.5rem; }
    .foto { flex: none; order: 2; position: relative; width: 6rem; aspect-ratio: 1; overflow: hidden; background: var(--color-superficie); border-radius: 4px; }
    .foto img { position: absolute; inset: 0; display: block; width: 100%; height: 100%; object-fit: cover; }
    .texto { min-width: 0; display: flex; flex-direction: column; gap: var(--sp-1); }
    .fecha { margin: 0; color: var(--color-texto-suave); font-size: var(--fs-chico); }
    .titulo { margin: 0; font-size: 1rem; font-weight: 600; line-height: 1.35; overflow-wrap: anywhere; }
    .titulo a { color: var(--color-texto); text-decoration: none; }
    .titulo a:hover { text-decoration: underline; }
    .titulo a::after { content: ''; position: absolute; inset: 0; }
    article:has(a:focus-visible) { outline: 3px solid var(--color-foco); outline-offset: 2px; }
    .titulo a:focus-visible { outline: none; }

    .destacada { display: block; padding: 0; }
    .destacada .foto { order: 0; width: auto; aspect-ratio: 16 / 9; border-radius: 0; margin: 0 calc(var(--margen-pagina) * -1) var(--sp-4); }
    .destacada .titulo { font-size: 1.5rem; line-height: 1.25; color: var(--color-profundo); }
    .destacada .titulo a { color: inherit; }
    .destacada .texto { gap: var(--sp-1); }

    @media (min-width: 45rem) {
      article:not(.destacada) { display: block; padding: 0; }
      article:not(.destacada) .foto { width: auto; aspect-ratio: 4 / 3; border-radius: 0; margin-bottom: var(--sp-3); }
      .destacada .foto { margin-left: 0; margin-right: 0; }
    }
    @media (min-width: 60rem) {
      .destacada.con-foto { display: grid; grid-template-columns: minmax(0, 3fr) minmax(0, 2fr); gap: var(--sp-7); align-items: center; }
      .destacada .foto { margin-bottom: 0; }
      .destacada .titulo { font-size: 2rem; }
    }
  `,
  template: `
    <article [class.destacada]="destacada()" [class.con-foto]="!!fotoUrl()">
      @if (fotoUrl(); as url) {
        <div class="foto">
          <img [src]="url" [alt]="alt()" width="600" height="400" [attr.loading]="destacada() ? 'eager' : 'lazy'" decoding="async" (error)="falloFoto.set(true)" />
        </div>
      }
      <div class="texto">
        <p class="fecha">{{ fecha() }}</p>
        <h3 class="titulo"><a [routerLink]="['/publicaciones', pub().slugId]">{{ pub().titulo }}</a></h3>
      </div>
    </article>
  `,
})
export class TarjetaNoticia {
  private readonly servicio = inject(PublicoService);

  readonly pub = input.required<PublicacionPublicaResumen>();
  readonly destacada = input(false);
  protected readonly falloFoto = signal(false);

  protected readonly fecha = computed(() => fechaDocumentoTexto(this.pub().fechaDocumento, this.pub().anioPeriodo));
  protected readonly alt = computed(() => `Foto de la noticia: ${this.pub().titulo}`);
  protected readonly fotoUrl = computed(() => {
    const f = primeraFoto(this.pub().archivos);
    return f && !this.falloFoto() ? this.servicio.urlVer(this.pub().id, f.archivoId) : null;
  });
}
