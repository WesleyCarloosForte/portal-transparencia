import { ChangeDetectionStrategy, Component, ElementRef, OnDestroy, input, signal, viewChild } from '@angular/core';
import { ContextoVisor } from './contexto-visor';

/** MP4: <video controls preload="metadata">, sin reproducción automática. Al cerrar se detiene y se suelta la conexión. */
@Component({
  selector: 'app-lector-video',
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: flex; flex-direction: column; height: 100%; min-height: 0; background: #000; }
    video { width: 100%; height: 100%; min-height: 0; max-height: 100%; background: #000; }
    .claro { background: var(--color-fondo); }
  `,
  template: `
    @if (contexto().tamanoBytes === 0) {
      <p class="visor-estado claro" role="status">El archivo está vacío y no hay nada para mostrar.</p>
    } @else {
      @if (estado() === 'cargando') { <p class="visor-estado claro" role="status">Cargando video...</p> }
      @if (estado() === 'error') {
        <div class="visor-estado claro" role="alert">
          <p class="alerta alerta-error">No se pudo cargar el video. Verifique su conexión; también puede descargarlo.</p>
          <button type="button" class="btn btn-secundario" (click)="reintentar()">Reintentar</button>
        </div>
      }
      @for (n of [intento()]; track n) {
        <video #v controls preload="metadata" playsinline [src]="contexto().urlVer" [attr.aria-label]="'Video ' + contexto().nombre"
               [hidden]="estado() === 'error'" (loadedmetadata)="estado.set('ok')" (error)="estado.set('error')">
          Su navegador no puede reproducir este video. Use el botón Descargar.
        </video>
      }
    }
  `,
})
export class LectorVideo implements OnDestroy {
  readonly contexto = input.required<ContextoVisor>();
  private readonly video = viewChild<ElementRef<HTMLVideoElement>>('v');

  protected readonly estado = signal<'cargando' | 'ok' | 'error'>('cargando');
  protected readonly intento = signal(0);

  protected reintentar(): void {
    this.liberar();
    this.estado.set('cargando');
    this.intento.update((n) => n + 1);
  }

  ngOnDestroy(): void { this.liberar(); }

  private liberar(): void {
    const v = this.video()?.nativeElement;
    if (!v) return;
    v.pause();
    v.removeAttribute('src');
    v.load();
  }
}
