import { ChangeDetectionStrategy, Component, TemplateRef, computed, input, signal, viewChild } from '@angular/core';
import { BotonIcono } from '../ui/boton-icono';
import { registrarControles } from './ranura-controles-visor';
import { ContextoVisor } from './contexto-visor';

const ZOOM_MIN = 1;
const ZOOM_MAX = 4;
const PASO = 0.5;

/**
 * PNG, JPEG y SVG. Siempre con <img>: el SVG nunca se inserta en el HTML (sus scripts no se ejecutan en un <img>)
 * y no se usa bypassSecurityTrust.
 */
@Component({
  selector: 'app-lector-imagen',
  imports: [BotonIcono],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: flex; flex-direction: column; height: 100%; min-height: 0; }
    .lienzo { flex: 1; min-height: 0; overflow: auto; display: flex; padding: .75rem; background: var(--color-superficie); }
    img { margin: auto; max-width: 100%; max-height: 100%; object-fit: contain; background: var(--color-fondo); }
    img.ampliada { max-width: none; max-height: none; height: auto; margin: 0 auto auto; object-fit: initial; }
    @media (max-width: 40rem) { .solo-ancho { display: none; } .lienzo { padding-bottom: 4rem; } }
  `,
  template: `
    <ng-template #controles>
      @if (contexto().tamanoBytes !== 0) {
        <app-boton-icono icono="menos" etiqueta="Alejar" [deshabilitado]="zoom() <= 1" (pulsado)="menos()" />
        <span class="visor-dato solo-ancho" aria-live="polite">{{ porcentaje() }}%</span>
        <app-boton-icono icono="mas" etiqueta="Acercar" [deshabilitado]="zoom() >= 4" (pulsado)="mas()" />
        <app-boton-icono icono="ajustar" etiqueta="Ajustar a la pantalla" titulo="Ajustar" [deshabilitado]="zoom() === 1" (pulsado)="zoom.set(1)" />
      }
    </ng-template>
    @if (contexto().tamanoBytes === 0) {
      <p class="visor-estado" role="status">El archivo está vacío y no hay nada para mostrar.</p>
    } @else {
      @if (estado() === 'cargando') { <p class="visor-estado" role="status">Cargando imagen...</p> }
      @if (estado() === 'error') {
        <div class="visor-estado" role="alert">
          <p class="alerta alerta-error">No se pudo cargar la imagen. Verifique su conexión; también puede descargarla.</p>
          <button type="button" class="btn btn-secundario" (click)="reintentar()">Reintentar</button>
        </div>
      }
      <div class="lienzo" tabindex="0" role="region" [attr.aria-label]="'Imagen ' + contexto().nombre" [hidden]="estado() === 'error'">
        @for (n of [intento()]; track n) {
          <img [src]="contexto().urlVer" [alt]="'Vista del archivo ' + contexto().nombre" [class.ampliada]="zoom() > 1"
               [style.width.%]="zoom() > 1 ? zoom() * 100 : null" [hidden]="estado() !== 'ok'" (load)="estado.set('ok')" (error)="estado.set('error')" />
        }
      </div>
    }
  `,
})
export class LectorImagen {
  readonly contexto = input.required<ContextoVisor>();
  private readonly controles = viewChild<TemplateRef<unknown>>('controles');

  constructor() { registrarControles(() => this.controles()); }

  protected readonly estado = signal<'cargando' | 'ok' | 'error'>('cargando');
  protected readonly zoom = signal(ZOOM_MIN);
  protected readonly intento = signal(0);
  protected readonly porcentaje = computed(() => Math.round(this.zoom() * 100));

  protected mas(): void { this.zoom.update((z) => Math.min(ZOOM_MAX, z + PASO)); }
  protected menos(): void { this.zoom.update((z) => Math.max(ZOOM_MIN, z - PASO)); }
  protected reintentar(): void { this.estado.set('cargando'); this.intento.update((n) => n + 1); }
}
