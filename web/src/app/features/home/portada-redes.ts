import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { RedesSociales } from '../../shared/models/redes-sociales';
import { RedesSocialesService } from '../publico/redes-sociales.service';

const esUrlFacebookValida = (url: string | null | undefined): boolean => {
  if (!url) return false;
  try {
    const u = new URL(url);
    return u.protocol === 'https:' && (u.hostname === 'facebook.com' || u.hostname === 'www.facebook.com' || u.hostname === 'fb.com');
  } catch {
    return false;
  }
};

const esUrlInstagramValida = (url: string | null | undefined): boolean => {
  if (!url) return false;
  try {
    const u = new URL(url);
    return u.protocol === 'https:' && (u.hostname === 'instagram.com' || u.hostname === 'www.instagram.com');
  } catch {
    return false;
  }
};

const embedInstagramUrl = (raw: string): string | null => {
  try {
    const u = new URL(raw);
    if (u.protocol !== 'https:') return null;
    if (u.hostname !== 'instagram.com' && u.hostname !== 'www.instagram.com') return null;
    const match = u.pathname.match(/^\/(p|reel)\/([A-Za-z0-9_-]+)/);
    if (!match) return null;
    return `https://www.instagram.com/${match[1]}/${match[2]}/embed/`;
  } catch {
    return null;
  }
};

/**
 * Bloque público de Redes Sociales (Facebook e Instagram).
 * Sin API de Meta: botones directos + embeds oficiales con carga diferida (lazy).
 */
@Component({
  selector: 'app-portada-redes',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; }
    section { border-top: 1px solid var(--color-borde-suave); padding-top: var(--sp-6); }
    h2 { margin: 0 0 var(--sp-2); color: var(--color-profundo); }
    .intro { margin: 0 0 var(--sp-4); color: var(--color-texto-suave); max-width: 44rem; }
    .botones { display: flex; flex-wrap: wrap; gap: var(--sp-3); margin-bottom: var(--sp-5); }
    .btn-red { display: inline-flex; align-items: center; gap: var(--sp-2); min-height: var(--alto-toque); padding: 0 var(--sp-4); border-radius: var(--radio, .375rem); font-weight: 600; text-decoration: none; border: 1px solid var(--color-profundo); color: var(--color-profundo); background: #fff; }
    .btn-red:hover { background: var(--color-profundo); color: #fff; }
    .embeds { display: grid; gap: var(--sp-5); grid-template-columns: minmax(0, 1fr); }
    @media (min-width: 48rem) { .embeds { grid-template-columns: repeat(auto-fit, minmax(20rem, 1fr)); } }
    iframe { width: 100%; border: 1px solid var(--color-borde-suave); border-radius: var(--radio, .375rem); background: #fff; }
    .fb-frame { height: 28rem; }
    .ig-frame { height: 30rem; }
  `,
  template: `
    @if (mostrar()) {
      <section aria-labelledby="t-redes">
        <h2 id="t-redes">Redes sociales</h2>
        <p class="intro">Seguí las novedades y avisos oficiales de la Municipalidad de Puerto Adela.</p>

        <div class="botones">
          @if (facebookUrl(); as fb) {
            <a class="btn-red" [href]="fb" target="_blank" rel="noopener noreferrer">
              Facebook oficial <span class="solo-lectores">(se abre en otra pestaña)</span>
            </a>
          }
          @if (instagramUrl(); as ig) {
            <a class="btn-red" [href]="ig" target="_blank" rel="noopener noreferrer">
              Instagram oficial <span class="solo-lectores">(se abre en otra pestaña)</span>
            </a>
          }
        </div>

        @if (fbEmbed() || igEmbeds().length > 0) {
          <div class="embeds">
            @if (fbEmbed(); as fbSrc) {
              <iframe
                class="fb-frame"
                title="Página oficial de Facebook de la Municipalidad de Puerto Adela"
                [src]="fbSrc"
                loading="lazy"
                referrerpolicy="strict-origin-when-cross-origin"
              ></iframe>
            }
            @for (igSrc of igEmbeds(); track igSrc) {
              <iframe
                class="ig-frame"
                [title]="'Publicación oficial de Instagram ' + ($index + 1)"
                [src]="igSrc"
                loading="lazy"
                referrerpolicy="strict-origin-when-cross-origin"
              ></iframe>
            }
          </div>
        }
      </section>
    }
  `,
})
export class PortadaRedes implements OnInit {
  private readonly servicio = inject(RedesSocialesService);
  private readonly sanitizer = inject(DomSanitizer);

  /** En Inicio respeta visibleEnInicio; en /noticias se puede forzar siempre visible si hay URLs. */
  readonly respetarVisibilidadInicio = input<boolean>(true);

  private readonly datos = signal<RedesSociales | null>(null);

  protected readonly facebookUrl = computed(() => {
    const url = this.datos()?.facebookUrl ?? null;
    return esUrlFacebookValida(url) ? url : null;
  });

  protected readonly instagramUrl = computed(() => {
    const url = this.datos()?.instagramUrl ?? null;
    return esUrlInstagramValida(url) ? url : null;
  });

  protected readonly fbEmbed = computed<SafeResourceUrl | null>(() => {
    const fb = this.facebookUrl();
    if (!fb) return null;
    const src = `https://www.facebook.com/plugins/page.php?href=${encodeURIComponent(fb)}&tabs=timeline&width=500&height=440&small_header=true&adapt_container_width=true&hide_cover=false&show_facepile=false`;
    return this.sanitizer.bypassSecurityTrustResourceUrl(src);
  });

  protected readonly igEmbeds = computed<SafeResourceUrl[]>(() => {
    const lista = this.datos()?.instagramPostsUrls ?? [];
    return lista
      .map((u) => embedInstagramUrl(u))
      .filter((u): u is string => u !== null)
      .slice(0, 6)
      .map((u) => this.sanitizer.bypassSecurityTrustResourceUrl(u));
  });

  protected readonly mostrar = computed(() => {
    const d = this.datos();
    if (!d) return false;
    if (this.respetarVisibilidadInicio() && !d.visibleEnInicio) return false;
    return Boolean(this.facebookUrl() || this.instagramUrl() || this.igEmbeds().length > 0);
  });

  ngOnInit(): void {
    this.servicio.obtener().subscribe({
      next: (r) => this.datos.set(r),
      error: () => undefined,
    });
  }
}
