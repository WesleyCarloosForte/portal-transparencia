import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { mensajeDeError } from '../../core/http/mensaje-de-error';
import { PublicacionPublicaResumen } from '../../shared/models/publicacion-publica-resumen';
import { fechaDocumentoTexto } from '../../shared/util/fecha-documento';
import { descripcionPeriodo } from '../../shared/util/periodo';
import { PublicoService } from '../publico/publico.service';
import { SECCION_NOTICIAS } from './portada-noticias';

/** Últimos documentos de transparencia (por período del documento, no por fecha de carga), con acceso al índice y al portal nacional. */
@Component({
  selector: 'app-portada-transparencia',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; }
    .cabecera { display: flex; flex-wrap: wrap; align-items: baseline; justify-content: space-between; gap: 0 var(--sp-4); margin-bottom: var(--sp-2); }
    h2 { margin: 0; }
    .todas, .externo { display: inline-flex; align-items: center; min-height: var(--alto-toque); font-weight: 600; }
    ul { list-style: none; margin: 0; padding: 0; }
    li { border-bottom: 1px solid var(--color-borde-suave); }
    li a { display: block; padding: var(--sp-3) 0; min-height: 3.5rem; color: var(--color-texto); text-decoration: none; overflow-wrap: anywhere; }
    .titulo { display: block; font-weight: 600; }
    a:hover .titulo { text-decoration: underline; }
    .periodo { display: block; color: var(--color-texto-suave); font-size: var(--fs-chico); }
    .portal { margin: var(--sp-3) 0 0; }
  `,
  template: `
    <section aria-labelledby="t-ultimos">
      <div class="cabecera">
        <h2 id="t-ultimos">Últimos documentos</h2>
        <a class="todas" routerLink="/transparencia">Ver toda la transparencia</a>
      </div>
      @if (cargando()) {
        <p role="status">Cargando documentos...</p>
      } @else if (error()) {
        <p class="alerta alerta-error" role="alert">{{ error() }}</p>
        <button type="button" class="btn btn-secundario" (click)="cargar()">Reintentar</button>
      } @else if (items().length === 0) {
        <p>Todavía no hay documentos publicados.</p>
      } @else {
        <ul aria-labelledby="t-ultimos">
          @for (d of items(); track d.id) {
            <li>
              <a [routerLink]="['/publicaciones', d.slugId]">
                <span class="titulo">{{ d.titulo }}</span>
                @if (periodo(d); as p) { <span class="periodo">{{ p }}</span> }
              </a>
            </li>
          }
        </ul>
      }
      <p class="portal">
        <a class="externo" href="https://informacionpublica.paraguay.gov.py/" target="_blank" rel="noopener noreferrer">Portal nacional de información pública<span class="solo-lectores"> (se abre en otra pestaña)</span></a>
      </p>
    </section>
  `,
})
export class PortadaTransparencia implements OnInit {
  private readonly servicio = inject(PublicoService);

  protected readonly items = signal<PublicacionPublicaResumen[]>([]);
  protected readonly cargando = signal(true);
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.cargar();
  }

  /** Período del documento; si no lo tiene, la fecha del documento. Nunca la fecha de carga. */
  protected periodo(d: PublicacionPublicaResumen): string {
    const texto = d.anioPeriodo !== null ? descripcionPeriodo(d.tipoPeriodo, d.anioPeriodo, d.numeroPeriodo) : fechaDocumentoTexto(d.fechaDocumento, null);
    // Si el título ya dice el período, no se repite debajo.
    return d.titulo.toLowerCase().includes(texto.toLowerCase()) ? '' : texto;
  }

  protected cargar(): void {
    this.cargando.set(true);
    this.error.set(null);
    // Las noticias tienen su propio bloque: la API las deja fuera de este listado. orden=periodo es por período/fecha del documento.
    this.servicio.publicaciones({ pagina: 1, tamano: 5, orden: 'periodo', excluirModuloSlug: SECCION_NOTICIAS }).subscribe({
      next: (d) => { this.items.set(d.items); this.cargando.set(false); },
      error: (e) => { this.error.set(mensajeDeError(e, 'No se pudieron cargar los últimos documentos.')); this.cargando.set(false); },
    });
  }
}
