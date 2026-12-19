import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { mensajeDeError } from '../../core/http/mensaje-de-error';
import { PublicacionPublicaResumen } from '../../shared/models/publicacion-publica-resumen';
import { IconoSitio } from '../../shared/ui/icono-sitio';
import { descripcionPeriodo } from '../../shared/util/periodo';
import { NombreIconoSitio } from '../../shared/ui/iconos-sitio';
import { PublicoService } from '../publico/publico.service';
import { SECCION_NOTICIAS } from './portada-noticias';

/** Bloque verde de Transparencia: tres entradas, botón al índice, portal nacional y últimos documentos (carga propia). */
@Component({
  selector: 'app-portada-transparencia',
  imports: [RouterLink, IconoSitio],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; background: var(--color-profundo); color: #fff; }
    .interior { max-width: var(--ancho-publico); margin: 0 auto; padding: 3rem var(--espacio); display: grid; grid-template-columns: minmax(0, 1.1fr) minmax(0, 1fr); gap: 2.5rem; }
    h2, h3 { color: #fff; margin: 0 0 .75rem; }
    h3 { font-size: 1.15rem; }
    p { margin: 0 0 1.25rem; max-width: 36rem; }
    .ultimos { grid-column: 1 / -1; }
    .entradas { list-style: none; margin: 0 0 1.25rem; padding: 0; }
    .entradas li { border-top: 1px solid rgba(225, 214, 168, .35); }
    .entradas a { display: flex; align-items: center; gap: .9rem; min-height: 3.5rem; padding: .8rem .25rem; color: #fff; text-decoration: none; }
    .entradas a:hover .nombre { text-decoration: underline; }
    .entradas .ico { display: inline-flex; align-items: center; justify-content: center; flex: none; width: 2.5rem; height: 2.5rem; border-radius: 50%; background: rgba(255, 255, 255, .1); color: var(--color-arena); }
    .entradas .texto { flex: 1; min-width: 0; }
    .entradas .nombre { display: block; font-weight: 700; }
    .entradas .sub { display: block; font-size: var(--texto-chico); color: rgba(255, 255, 255, .8); }
    .portal { margin: 0; padding-top: 1rem; border-top: 1px solid rgba(225, 214, 168, .35); }
    .acciones-bloque { display: flex; flex-wrap: wrap; align-items: center; gap: .75rem 1.5rem; }
    .btn-arena { background: var(--color-arena); color: var(--color-profundo); border-color: var(--color-arena); }
    .btn-arena:hover { background: #fff; border-color: #fff; color: var(--color-profundo); }
    a.externo { color: #fff; display: inline-flex; align-items: center; gap: .4rem; min-height: 2.75rem; }
    :host a:focus-visible, :host button:focus-visible { outline-color: var(--color-arena); }
    .docs { list-style: none; margin: 0; padding: 0; }
    .docs li { border-top: 1px solid rgba(225, 214, 168, .35); }
    .docs li:last-child { border-bottom: 1px solid rgba(225, 214, 168, .35); }
    .docs a { display: block; padding: .7rem 0; color: #fff; text-decoration: none; overflow-wrap: anywhere; }
    .docs a:hover span.titulo { text-decoration: underline; }
    .docs .titulo { display: block; font-weight: 600; }
    .docs .periodo { display: block; color: var(--color-arena); font-size: var(--texto-chico); }
    .alerta-error { background: #fff; }
    @media (max-width: 56rem) { .interior { grid-template-columns: minmax(0, 1fr); gap: 2rem; padding-top: 2.25rem; padding-bottom: 2.25rem; } }
  `,
  template: `
    <section class="interior" aria-labelledby="t-transp">
      <div>
        <h2 id="t-transp">Transparencia</h2>
        <p>Consulte y descargue la información pública de la Municipalidad de Puerto Adela.</p>
        <div class="acciones-bloque">
          <a class="btn btn-arena" routerLink="/transparencia">Ver toda la transparencia</a>
        </div>
      </div>
      <div>
        <ul class="entradas">
          @for (e of entradas; track e.ruta) {
            <li>
              <a [routerLink]="e.ruta">
                <span class="ico"><app-icono-sitio [nombre]="e.icono" /></span>
                <span class="texto"><span class="nombre">{{ e.nombre }}</span><span class="sub">{{ e.sub }}</span></span>
                <app-icono-sitio nombre="flecha" />
              </a>
            </li>
          }
        </ul>
        <p class="portal">
          <a class="externo" href="https://informacionpublica.paraguay.gov.py/" target="_blank" rel="noopener noreferrer">
            Portal nacional de información pública <app-icono-sitio nombre="externo" /><span class="solo-lectores">(se abre en otra pestaña)</span>
          </a>
        </p>
      </div>
      <div class="ultimos">
        <h3 id="t-ultimos">Últimos documentos</h3>
        @if (cargando()) {
          <p role="status">Cargando documentos...</p>
        } @else if (error()) {
          <p class="alerta alerta-error" role="alert">{{ error() }}</p>
          <button type="button" class="btn btn-arena" (click)="cargar()">Reintentar</button>
        } @else if (items().length === 0) {
          <p>Todavía no hay documentos publicados.</p>
        } @else {
          <ul class="docs" aria-labelledby="t-ultimos">
            @for (d of items(); track d.id) {
              <li>
                <a [routerLink]="['/publicaciones', d.slugId]">
                  <span class="titulo">{{ d.titulo }}</span>
                  <span class="periodo">{{ periodo(d) }}</span>
                </a>
              </li>
            }
          </ul>
        }
      </div>
    </section>
  `,
})
export class PortadaTransparencia implements OnInit {
  private readonly servicio = inject(PublicoService);

  protected readonly entradas: { nombre: string; sub: string; ruta: string; icono: NombreIconoSitio }[] = [
    { nombre: 'Nóminas', sub: 'Nóminas mensuales de funcionarios (SICCA)', ruta: '/nominas', icono: 'nominas' },
    { nombre: 'Presupuesto', sub: 'Ordenanzas y presupuesto', ruta: '/transparencia/ordenanzas-y-presupuesto', icono: 'presupuesto' },
    { nombre: 'Rendición de cuentas', sub: 'Rendición de cuentas y CGR', ruta: '/transparencia/rendicion-de-cuentas-cgr', icono: 'rendicion' },
  ];
  protected readonly items = signal<PublicacionPublicaResumen[]>([]);
  protected readonly cargando = signal(true);
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.cargar();
  }

  protected periodo(d: PublicacionPublicaResumen): string {
    return descripcionPeriodo(d.tipoPeriodo, d.anioPeriodo, d.numeroPeriodo);
  }

  protected cargar(): void {
    this.cargando.set(true);
    this.error.set(null);
    // Las noticias tienen su propio bloque: la API las deja fuera de este listado.
    this.servicio.publicaciones({ pagina: 1, tamano: 5, orden: 'periodo', excluirModuloSlug: SECCION_NOTICIAS }).subscribe({
      next: (d) => {
        this.items.set(d.items);
        this.cargando.set(false);
      },
      error: (e) => { this.error.set(mensajeDeError(e, 'No se pudieron cargar los últimos documentos.')); this.cargando.set(false); },
    });
  }
}
