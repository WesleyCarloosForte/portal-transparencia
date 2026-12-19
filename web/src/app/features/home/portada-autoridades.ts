import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { EstadoCarga } from '../../shared/ui/estado-carga';
import { IconoSitio } from '../../shared/ui/icono-sitio';
import { TEXTO_PENDIENTE } from '../../shared/util/texto-pendiente';
import { iconoDeContenido } from '../../shared/util/icono-contenido';
import { CargaContenidos } from '../institucional/carga-contenidos';
import { ContenidosPublicosService } from '../institucional/contenidos-publicos.service';

/** Autoridades de la base (Intendencia y Junta), con enlace a /autoridades. Sin nombres ni fotos si no están confirmados. */
@Component({
  selector: 'app-portada-autoridades',
  imports: [RouterLink, EstadoCarga, IconoSitio],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; }
    .cabecera { display: flex; flex-wrap: wrap; align-items: baseline; justify-content: space-between; gap: .5rem 1rem; margin-bottom: 1rem; }
    h2 { margin: 0; }
    .todas { display: inline-flex; align-items: center; gap: .4rem; min-height: 2.75rem; font-weight: 600; }
    ul { list-style: none; margin: 0; padding: 0; display: grid; grid-template-columns: repeat(auto-fit, minmax(min(18rem, 100%), 1fr)); gap: 1rem; }
    li { padding: 1rem 1.1rem; background: var(--color-superficie); border-left: 6px solid var(--color-primario); border-radius: var(--radio); min-width: 0; }
    .ico { display: inline-flex; align-items: center; justify-content: center; width: 2.5rem; height: 2.5rem; margin-bottom: .6rem; border-radius: 50%; background: #fff; color: var(--color-primario); }
    h3 { margin: 0 0 .25rem; font-size: 1.1rem; overflow-wrap: anywhere; }
    p { margin: 0 0 .35rem; overflow-wrap: anywhere; }
    .pendiente { font-size: var(--texto-chico); font-style: italic; color: var(--color-texto-suave); }
  `,
  template: `
    <section aria-labelledby="t-autoridades">
      <div class="cabecera">
        <h2 id="t-autoridades">Autoridades</h2>
        <a class="todas" routerLink="/autoridades">Ver autoridades <app-icono-sitio nombre="flecha" /></a>
      </div>
      <app-estado-carga [cargando]="carga.cargando()" [error]="carga.error()" [vacio]="carga.items().length === 0" textoCarga="Cargando autoridades..." textoVacio="Todavía no hay información de autoridades publicada." (reintentar)="carga.cargar()">
        <ul>
          @for (a of carga.items(); track a.clave) {
            <li>
              <span class="ico"><app-icono-sitio [nombre]="icono(a.clave, a.categoria)" /></span>
              <h3>{{ a.titulo }}</h3>
              @if (a.texto) { <p>{{ a.texto }}</p> }
              @if (a.pendienteConfirmacion) { <p class="pendiente">Nombres: {{ pendiente }}</p> }
            </li>
          }
        </ul>
      </app-estado-carga>
    </section>
  `,
})
export class PortadaAutoridades {
  protected readonly pendiente = TEXTO_PENDIENTE;
  protected readonly carga = new CargaContenidos(inject(ContenidosPublicosService), 'autoridad', 'No se pudieron cargar las autoridades.');

  protected readonly icono = iconoDeContenido;

  constructor() {
    this.carga.cargar();
  }
}
