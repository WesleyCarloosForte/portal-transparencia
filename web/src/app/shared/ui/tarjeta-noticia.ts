import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PublicoService } from '../../features/publico/publico.service';
import { PublicacionPublicaResumen } from '../models/publicacion-publica-resumen';
import { fechaDocumentoTexto } from '../util/fecha-documento';
import { primeraFoto } from '../util/foto-publicacion';

/**
 * Noticia en tarjeta: foto (primer archivo de imagen), fecha original del documento y título original.
 * Sin foto, o si la foto no carga, queda un diseño solo de texto; nunca se muestra una imagen inventada.
 */
@Component({
  selector: 'app-tarjeta-noticia',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; height: 100%; min-width: 0; }
    article { position: relative; height: 100%; display: flex; flex-direction: column; background: #fff; border: 1px solid var(--color-borde-suave); border-radius: var(--radio); overflow: hidden; }
    article.sin-foto { border-top: 5px solid var(--color-primario); background: var(--color-superficie); }
    .foto { display: block; position: relative; overflow: hidden; aspect-ratio: 3 / 2; background: var(--color-superficie); }
    .foto img { position: absolute; inset: 0; display: block; width: 100%; height: 100%; object-fit: cover; }
    .texto { padding: .9rem 1rem 1.1rem; display: flex; flex-direction: column; gap: .35rem; flex: 1; }
    .fecha { margin: 0; color: var(--color-texto-suave); font-size: var(--texto-chico); font-weight: 600; }
    h3 { margin: 0; font-size: 1.1rem; line-height: 1.35; overflow-wrap: anywhere; }
    h3 a { color: var(--color-profundo); text-decoration: none; }
    h3 a:hover { text-decoration: underline; text-decoration-thickness: 2px; }
    h3 a::after { content: ''; position: absolute; inset: 0; }
    article:has(a:focus-visible) { outline: 3px solid var(--color-foco); outline-offset: 2px; }
    h3 a:focus-visible { outline: none; }
    .sin-foto h3 { font-size: 1.2rem; }
  `,
  template: `
    <article [class.sin-foto]="!fotoUrl()">
      @if (fotoUrl(); as url) {
        <div class="foto">
          <img [src]="url" [alt]="alt()" width="600" height="400" loading="lazy" decoding="async" (error)="falloFoto.set(true)" />
        </div>
      }
      <div class="texto">
        <p class="fecha">{{ fecha() }}</p>
        <h3><a [routerLink]="['/publicaciones', pub().slugId]">{{ pub().titulo }}</a></h3>
      </div>
    </article>
  `,
})
export class TarjetaNoticia {
  private readonly servicio = inject(PublicoService);

  readonly pub = input.required<PublicacionPublicaResumen>();
  protected readonly falloFoto = signal(false);

  protected readonly fecha = computed(() => fechaDocumentoTexto(this.pub().fechaDocumento, this.pub().anioPeriodo));
  protected readonly alt = computed(() => `Foto de la noticia: ${this.pub().titulo}`);
  protected readonly fotoUrl = computed(() => {
    const f = primeraFoto(this.pub().archivos);
    return f && !this.falloFoto() ? this.servicio.urlVer(this.pub().id, f.archivoId) : null;
  });
}
