import { ChangeDetectionStrategy, Component, ElementRef, inject, input, OnDestroy, signal } from '@angular/core';
import { PublicoService } from '../../features/publico/publico.service';
import { ArchivoPublico } from '../models/archivo-publico';

/**
 * Videos de una publicación en reproductores directos (sin modal, sin nombres de archivo, tipo ni tamaño).
 * Sin reproducción automática; "#t=0.1" hace que el navegador (también Safari/iOS) muestre un fotograma inicial.
 * Si un video no carga, aviso breve y el enlace de descarga sigue disponible. Al salir de la página se detienen todos.
 */
@Component({
  selector: 'app-reproductor-videos',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; margin: 0 calc(var(--margen-pagina) * -1) var(--sp-5); }
    ul { list-style: none; margin: 0; padding: 0; display: grid; gap: var(--sp-5); }
    figure { margin: 0; display: grid; gap: var(--sp-1); }
    .marco { aspect-ratio: 16 / 9; max-height: 36rem; width: 100%; background: #000; overflow: hidden; display: grid; }
    video { display: block; width: 100%; height: 100%; object-fit: contain; background: #000; }
    .fallo { margin: 0; padding: var(--sp-4); align-self: center; text-align: center; color: var(--color-texto-suave); background: var(--color-superficie); height: 100%; box-sizing: border-box; display: grid; place-items: center; }
    .descarga { font-size: var(--fs-chico); justify-self: start; min-height: var(--alto-toque); display: inline-flex; align-items: center; margin-left: var(--margen-pagina); }
    @media (min-width: 45rem) { :host { margin-left: 0; margin-right: 0; } .marco { border-radius: var(--radio); } .descarga { margin-left: 0; } }
  `,
  template: `
    <ul>
      @for (a of videos(); track a.archivoId; let i = $index) {
        <li>
          <figure>
            <div class="marco">
              @if (fallidos().has(a.archivoId)) {
                <p class="fallo" role="status">No se pudo cargar el video{{ videos().length > 1 ? ' ' + (i + 1) + ' de ' + videos().length : '' }}. Puede descargarlo.</p>
              } @else {
                <video controls playsinline preload="metadata" [src]="url(a)" [attr.aria-label]="etiqueta(i)" (error)="fallar(a.archivoId)">
                  Su navegador no puede reproducir este video. Use el enlace Descargar video.
                </video>
              }
            </div>
            <a class="descarga" [href]="descarga(a)" [attr.aria-label]="'Descargar ' + etiqueta(i)">Descargar video</a>
          </figure>
        </li>
      }
    </ul>
  `,
})
export class ReproductorVideos implements OnDestroy {
  private readonly servicio = inject(PublicoService);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  readonly publicacionId = input.required<string>();
  readonly titulo = input.required<string>();
  readonly videos = input.required<readonly ArchivoPublico[]>();

  protected readonly fallidos = signal<ReadonlySet<string>>(new Set());

  protected url(a: ArchivoPublico): string {
    return `${this.servicio.urlVer(this.publicacionId(), a.archivoId)}#t=0.1`;
  }

  protected descarga(a: ArchivoPublico): string {
    return this.servicio.urlDescarga(this.publicacionId(), a.archivoId);
  }

  protected etiqueta(i: number): string {
    return this.videos().length > 1 ? `${this.titulo()}, video ${i + 1} de ${this.videos().length}` : `${this.titulo()}, video`;
  }

  protected fallar(id: string): void {
    this.fallidos.update((s) => new Set(s).add(id));
  }

  ngOnDestroy(): void {
    // Detiene y suelta la conexión de cada video al salir de la página.
    for (const v of Array.from(this.host.nativeElement.querySelectorAll('video'))) {
      v.pause();
      v.removeAttribute('src');
      v.load();
    }
  }
}
