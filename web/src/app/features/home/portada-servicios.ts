import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { EstadoCarga } from '../../shared/ui/estado-carga';
import { IconoSitio } from '../../shared/ui/icono-sitio';
import { iconoDeContenido } from '../../shared/util/icono-contenido';
import { CargaContenidos } from '../institucional/carga-contenidos';
import { ContenidosPublicosService } from '../institucional/contenidos-publicos.service';

/** Hasta 6 servicios de la base, con enlace a /servicios. Si la carga falla, solo falla este bloque. */
@Component({
  selector: 'app-portada-servicios',
  imports: [RouterLink, EstadoCarga, IconoSitio],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; }
    .cabecera { display: flex; flex-wrap: wrap; align-items: baseline; justify-content: space-between; gap: .5rem 1rem; margin-bottom: 1rem; }
    h2 { margin: 0; }
    .todas { display: inline-flex; align-items: center; gap: .4rem; min-height: 2.75rem; font-weight: 600; }
    ul { list-style: none; margin: 0; padding: 0; display: grid; grid-template-columns: repeat(auto-fit, minmax(min(16rem, 100%), 1fr)); gap: 1rem; }
    li { padding: 1rem; background: #fff; border: 1px solid var(--color-borde-suave); border-top: 5px solid var(--color-primario); border-radius: var(--radio); min-width: 0; }
    .ico { display: inline-flex; align-items: center; justify-content: center; width: 2.5rem; height: 2.5rem; margin-bottom: .6rem; border-radius: 50%; background: var(--color-superficie); color: var(--color-primario); }
    .cat { margin: 0 0 .25rem; font-size: var(--texto-chico); font-weight: 600; color: var(--color-texto-suave); }
    .ver { display: inline-flex; align-items: center; gap: .4rem; min-height: 2.75rem; margin-top: .25rem; font-weight: 600; }
    h3 { margin: 0 0 .25rem; font-size: 1.1rem; overflow-wrap: anywhere; }
    p { margin: 0; overflow-wrap: anywhere; }
  `,
  template: `
    <section aria-labelledby="t-servicios">
      <div class="cabecera">
        <h2 id="t-servicios">Servicios</h2>
        <a class="todas" routerLink="/servicios">Ver todos los servicios <app-icono-sitio nombre="flecha" /></a>
      </div>
      <app-estado-carga [cargando]="carga.cargando()" [error]="carga.error()" [vacio]="visibles().length === 0" textoCarga="Cargando servicios..." textoVacio="Todavía no hay servicios publicados." (reintentar)="carga.cargar()">
        <ul>
          @for (s of visibles(); track s.clave) {
            <li>
              <span class="ico"><app-icono-sitio [nombre]="icono(s.clave, s.categoria)" /></span>
              @if (s.categoria) { <p class="cat">{{ s.categoria }}</p> }
              <h3>{{ s.titulo }}</h3>
              @if (s.texto) { <p>{{ s.texto }}</p> }
              <a class="ver" routerLink="/servicios" [queryParams]="s.categoria ? { categoria: s.categoria } : {}">Ver información <span class="solo-lectores">sobre {{ s.titulo }}</span> <app-icono-sitio nombre="flecha" /></a>
            </li>
          }
        </ul>
      </app-estado-carga>
    </section>
  `,
})
export class PortadaServicios {
  protected readonly carga = new CargaContenidos(inject(ContenidosPublicosService), 'servicio', 'No se pudieron cargar los servicios.');
  protected readonly visibles = computed(() => this.carga.items().slice(0, 6));

  protected readonly icono = iconoDeContenido;

  constructor() {
    this.carga.cargar();
  }
}
