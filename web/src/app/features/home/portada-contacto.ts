import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';

/** Cierre de la portada: lleva a /contacto, donde están los datos publicados (o su estado pendiente). Sin datos propios. */
@Component({
  selector: 'app-portada-contacto',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; }
    section { padding-top: var(--sp-5); border-top: 1px solid var(--color-borde-suave); }
    h2 { margin: 0 0 var(--sp-2); }
    p { margin: 0 0 var(--sp-2); max-width: 40rem; }
    a { display: inline-flex; align-items: center; min-height: var(--alto-toque); font-weight: 600; }
  `,
  template: `
    <section aria-labelledby="t-contacto-portada">
      <h2 id="t-contacto-portada">Contacto</h2>
      <p>Dirección, correo, teléfono y horario de atención de la Municipalidad de Puerto Adela.</p>
      <a routerLink="/contacto">Ver datos de contacto</a>
    </section>
  `,
})
export class PortadaContacto {}
