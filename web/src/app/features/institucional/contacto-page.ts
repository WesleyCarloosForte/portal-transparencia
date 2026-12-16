import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { ContenidoPublico } from '../../shared/models/contenido-publico';
import { EncabezadoPagina } from '../../shared/ui/encabezado-pagina';
import { EstadoCarga } from '../../shared/ui/estado-carga';
import { IconoSitio } from '../../shared/ui/icono-sitio';
import { correoValido, enlaceMapa, telefonoParaEnlace } from '../../shared/util/datos-contacto';
import { TEXTO_PENDIENTE } from '../../shared/util/texto-pendiente';
import { CargaContenidos } from './carga-contenidos';
import { ContenidosPublicosService } from './contenidos-publicos.service';

interface FilaContacto {
  clave: string;
  etiqueta: string;
  valor: string;
  pendiente: boolean;
  href: string | null;
  mapa: string | null;
}

const ORDEN = ['contacto-direccion', 'contacto-correo', 'contacto-telefono', 'contacto-horario'];

/** /contacto: dirección, correo, teléfono y horario. Los vacíos dicen "Pendiente de confirmación municipal". Sin formulario. */
@Component({
  selector: 'app-contacto-page',
  imports: [EncabezadoPagina, EstadoCarga, IconoSitio],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .cuerpo { max-width: var(--ancho-publico); margin: 0 auto; padding: 1.5rem var(--espacio) 3rem; display: grid; gap: 2rem; }
    dl { margin: 0; display: grid; grid-template-columns: repeat(auto-fit, minmax(min(15rem, 100%), 1fr)); gap: 1rem; }
    dl > div { padding: 1rem 1.1rem; background: #fff; border: 1px solid var(--color-borde-suave); border-radius: var(--radio); min-width: 0; }
    dt { font-size: var(--texto-chico); font-weight: 600; color: var(--color-texto-suave); }
    dd { margin: .25rem 0 0; font-size: 1.1rem; font-weight: 600; overflow-wrap: anywhere; white-space: pre-line; }
    dd.pendiente { font-weight: 400; font-style: italic; color: var(--color-texto-suave); }
    dd a { display: inline-flex; align-items: center; gap: .4rem; min-height: 2.75rem; }
    .mapa { display: inline-flex; align-items: center; gap: .4rem; min-height: 2.75rem; font-size: 1rem; font-weight: 600; }
    .nacional { padding: 1.1rem 1.25rem; background: var(--color-superficie); border-radius: var(--radio); max-width: 46rem; }
    .nacional h2 { margin: 0 0 .35rem; font-size: 1.2rem; }
    .nacional p { margin: 0 0 .5rem; }
  `,
  template: `
    <app-encabezado-pagina titulo="Contacto" bajada="Cómo comunicarse con la Municipalidad de Puerto Adela." />
    <main id="contenido" tabindex="-1" class="cuerpo">
      <app-estado-carga [cargando]="carga.cargando()" [error]="carga.error()" [vacio]="filas().length === 0" textoCarga="Cargando datos de contacto..." textoVacio="Todavía no hay datos de contacto publicados." (reintentar)="carga.cargar()">
        <dl>
          @for (f of filas(); track f.clave) {
            <div>
              <dt>{{ f.etiqueta }}</dt>
              @if (f.pendiente) {
                <dd class="pendiente">{{ textoPendiente }}</dd>
              } @else {
                <dd>
                  @if (f.href) { <a [href]="f.href">{{ f.valor }}</a> } @else { {{ f.valor }} }
                </dd>
                @if (f.mapa) {
                  <a class="mapa" [href]="f.mapa" target="_blank" rel="noopener noreferrer">Ver en el mapa <app-icono-sitio nombre="externo" /><span class="solo-lectores">(se abre en otra pestaña)</span></a>
                }
              }
            </div>
          }
        </dl>
      </app-estado-carga>
      <section class="nacional" aria-labelledby="t-nacional">
        <h2 id="t-nacional">Acceso a la información pública</h2>
        <p>También podés hacer una solicitud en el portal nacional de acceso a la información pública.</p>
        <a href="https://informacionpublica.paraguay.gov.py/" target="_blank" rel="noopener noreferrer">Ir al portal nacional <app-icono-sitio nombre="externo" /><span class="solo-lectores">(se abre en otra pestaña)</span></a>
      </section>
    </main>
  `,
})
export class ContactoPage {
  protected readonly textoPendiente = TEXTO_PENDIENTE;
  protected readonly carga = new CargaContenidos(inject(ContenidosPublicosService), 'contacto', 'No se pudieron cargar los datos de contacto. Intente nuevamente.');

  protected readonly filas = computed<FilaContacto[]>(() => {
    const porClave = new Map(this.carga.items().map((c) => [c.clave, c]));
    return ORDEN.map((k) => porClave.get(k)).filter((c): c is ContenidoPublico => !!c).map(fila);
  });

  constructor() {
    this.carga.cargar();
  }
}

function fila(c: ContenidoPublico): FilaContacto {
  const valor = c.texto.trim();
  const base = { clave: c.clave, etiqueta: c.titulo, valor, pendiente: valor === '', href: null, mapa: null };
  if (valor === '') return base;
  if (c.clave === 'contacto-correo') {
    const correo = correoValido(valor);
    return { ...base, href: correo ? `mailto:${correo}` : null };
  }
  if (c.clave === 'contacto-telefono') {
    const tel = telefonoParaEnlace(valor);
    return { ...base, href: tel ? `tel:${tel}` : null };
  }
  if (c.clave === 'contacto-direccion') return { ...base, mapa: enlaceMapa(valor) };
  return base;
}
