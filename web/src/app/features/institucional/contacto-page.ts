import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { ContenidoPublico } from '../../shared/models/contenido-publico';
import { EstadoCarga } from '../../shared/ui/estado-carga';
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
  imports: [EstadoCarga],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .bajada { margin: calc(var(--sp-3) * -1) 0 var(--sp-5); max-width: 42rem; color: var(--color-texto-suave); }
    dl { margin: 0; }
    dl > div { padding: var(--sp-4) 0; border-top: 1px solid var(--color-borde-suave); min-width: 0; display: grid; gap: var(--sp-1); }
    dt { font-weight: 600; color: var(--color-profundo); }
    dd { margin: 0; overflow-wrap: anywhere; white-space: pre-line; }
    dd.pendiente { font-style: italic; color: var(--color-texto-suave); }
    dd a, .mapa, .nacional a { display: inline-flex; align-items: center; min-height: var(--alto-toque); font-weight: 600; }
    .mapa { justify-self: start; }
    .nacional { margin-top: var(--sp-6); padding-top: var(--sp-5); border-top: 1px solid var(--color-borde-suave); max-width: 42rem; }
    .nacional h2 { margin: 0 0 var(--sp-2); }
    .nacional p { margin: 0 0 var(--sp-1); }
    @media (min-width: 45rem) {
      dl > div { grid-template-columns: minmax(0, 1fr) minmax(0, 2fr); column-gap: var(--sp-7); align-items: baseline; }
      .mapa { grid-column: 2; }
    }
  `,
  template: `
    <main id="contenido" tabindex="-1" class="contenedor">
      <h1>Contacto</h1>
      <p class="bajada">Cómo comunicarse con la Municipalidad de Puerto Adela.</p>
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
                  <a class="mapa" [href]="f.mapa" target="_blank" rel="noopener noreferrer">Ver en el mapa<span class="solo-lectores"> (se abre en otra pestaña)</span></a>
                }
              }
            </div>
          }
        </dl>
      </app-estado-carga>
      <section class="nacional" aria-labelledby="t-nacional">
        <h2 id="t-nacional">Acceso a la información pública</h2>
        <p>También podés hacer una solicitud en el portal nacional de acceso a la información pública.</p>
        <a href="https://informacionpublica.paraguay.gov.py/" target="_blank" rel="noopener noreferrer">Ir al portal nacional<span class="solo-lectores"> (se abre en otra pestaña)</span></a>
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
