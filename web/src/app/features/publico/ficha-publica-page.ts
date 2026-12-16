import { ChangeDetectionStrategy, Component, effect, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { mensajeDeError } from '../../core/http/mensaje-de-error';
import { PublicacionPublicaDetalle } from '../../shared/models/publicacion-publica-detalle';
import { FechaDocumentoPipe } from '../../shared/pipes/fecha-documento.pipe';
import { FechaPyPipe } from '../../shared/pipes/fecha-py.pipe';
import { CabeceraPublica } from '../../shared/ui/cabecera-publica';
import { descripcionPeriodo } from '../../shared/util/periodo';
import { PublicoService } from './publico.service';

export function tamanoLegible(bytes: number): string {
  if (bytes < 1024) return `${bytes} bytes`;
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1).replace('.', ',')} KB`;
  return `${(bytes / (1024 * 1024)).toFixed(1).replace('.', ',')} MB`;
}

@Component({
  selector: 'app-ficha-publica-page',
  imports: [RouterLink, CabeceraPublica, FechaPyPipe, FechaDocumentoPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-cabecera-publica />
    <main id="contenido" tabindex="-1" class="contenedor">
      <p><a routerLink="/nominas">Volver a Nóminas</a></p>
      @if (cargando()) {
        <p role="status">Cargando...</p>
      } @else if (noEncontrada()) {
        <h1>No encontramos esta publicación</h1>
        <p>Puede que el enlace sea incorrecto o que la publicación todavía no esté disponible.</p>
      } @else if (error()) {
        <p class="alerta alerta-error" role="alert">{{ error() }}</p>
        <button type="button" class="btn btn-secundario" (click)="cargar()">Reintentar</button>
      } @else if (ficha(); as f) {
        <h1>{{ f.titulo }}</h1>
        @if (f.estado === 'retirada') {
          <p class="alerta alerta-aviso" role="status">Esta publicación fue retirada y ya no está disponible para descarga.</p>
        } @else {
          @if (f.resumen) { <p>{{ f.resumen }}</p> }
          <dl class="datos">
            <div><dt>Período</dt><dd>{{ periodo(f) }}</dd></div>
            <div><dt>Fecha del documento</dt><dd>{{ f.fechaDocumento | fechaDocumento }}</dd></div>
            <div><dt>Publicada</dt><dd>{{ f.publicadoEnUtc | fechaPy }}</dd></div>
            <div><dt>Versión</dt><dd>{{ f.version }}</dd></div>
            @if (f.dependencia) { <div><dt>Dependencia</dt><dd>{{ f.dependencia }}</dd></div> }
            @if (f.tipoDocumento) { <div><dt>Tipo de documento</dt><dd>{{ f.tipoDocumento }}</dd></div> }
            @if (f.referencia) { <div><dt>Referencia</dt><dd>{{ f.referencia }}</dd></div> }
            @if (f.procedencia) { <div><dt>Procedencia</dt><dd>{{ f.procedencia }}</dd></div> }
          </dl>

          <section aria-labelledby="t-archivos">
            <h2 id="t-archivos">Archivos</h2>
            @if (f.archivos.length === 0) {
              <p>Esta publicación no tiene archivos.</p>
            } @else {
              <ul class="lista-archivos">
                @for (a of f.archivos; track a.archivoId) {
                  <li>
                    <a class="btn btn-secundario" [href]="urlDescarga(f, a.archivoId)" download>
                      Descargar {{ a.etiqueta || a.nombre }}
                    </a>
                    <span class="ayuda">{{ a.nombre }} · {{ a.tipoValidado.toUpperCase() }} · {{ tamano(a.tamanoBytes) }}</span>
                  </li>
                }
              </ul>
            }
          </section>

          @if (f.historial.length > 0) {
            <section aria-labelledby="t-historial">
              <h2 id="t-historial">Historial de versiones</h2>
              <ul>
                @for (h of f.historial; track h.version) {
                  <li>Versión {{ h.version }}, publicada el {{ h.publicadoEnUtc | fechaPy }}{{ h.version === f.version ? ' (vigente)' : '' }}</li>
                }
              </ul>
            </section>
          }
        }
      }
    </main>
  `,
})
export class FichaPublicaPage {
  private readonly servicio = inject(PublicoService);

  readonly slugId = input.required<string>();

  protected readonly ficha = signal<PublicacionPublicaDetalle | null>(null);
  protected readonly cargando = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly noEncontrada = signal(false);

  constructor() {
    effect(() => {
      this.slugId();
      this.cargar();
    });
  }

  protected cargar(): void {
    this.cargando.set(true);
    this.error.set(null);
    this.noEncontrada.set(false);
    this.servicio.publicacion(this.slugId()).subscribe({
      next: (f) => { this.ficha.set(f); this.cargando.set(false); },
      error: (e) => {
        this.ficha.set(null);
        this.cargando.set(false);
        if (e instanceof HttpErrorResponse && e.status === 404) this.noEncontrada.set(true);
        else this.error.set(mensajeDeError(e, 'No se pudo cargar la publicación. Intente nuevamente.'));
      },
    });
  }

  protected periodo(f: PublicacionPublicaDetalle): string {
    return descripcionPeriodo(f.tipoPeriodo, f.anioPeriodo, f.numeroPeriodo);
  }

  protected urlDescarga(f: PublicacionPublicaDetalle, archivoId: string): string {
    return this.servicio.urlDescarga(f.id, archivoId);
  }

  protected tamano(bytes: number): string {
    return tamanoLegible(bytes);
  }
}
