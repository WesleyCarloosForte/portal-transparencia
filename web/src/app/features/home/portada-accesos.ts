import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';

/** Accesos rápidos de la portada: base del hero, sobre carbón sólido, con icono lineal, nombre y flecha. */
@Component({
  selector: 'app-portada-accesos',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    :host { display: block; background: var(--color-profundo); border-top: 1px solid rgb(255 255 255 / .12); }
    ul { list-style: none; display: grid; grid-template-columns: repeat(2, 1fr); max-width: var(--ancho-publico); margin: 0 auto; padding: 0 var(--margen-pagina); }
    li { border-top: 1px solid rgb(255 255 255 / .16); }
    li:nth-child(-n + 2) { border-top: 0; }
    li:nth-child(even) { border-left: 1px solid rgb(255 255 255 / .16); }
    li:nth-child(odd) a { padding-left: 0; }
    a { position: relative; display: flex; align-items: center; gap: var(--sp-3); height: 100%; min-height: 4.25rem; padding: var(--sp-3) var(--sp-3); color: #fff; font-weight: 600; line-height: 1.25; text-decoration: none; }
    a::before { content: ''; position: absolute; left: 0; right: 0; top: -1px; height: 2px; background: var(--color-rojo); transform: scaleX(0); transform-origin: left; }
    a:hover::before, a:focus-visible::before { transform: scaleX(1); }
    a:focus-visible { outline: 3px solid #fff; outline-offset: -3px; }
    .ico { width: 1.5rem; height: 1.5rem; flex: none; fill: none; stroke: currentColor; stroke-width: 1.5; stroke-linecap: round; stroke-linejoin: round; }
    .nombre { flex: 1; min-width: 0; overflow-wrap: anywhere; }
    .flecha { display: none; width: 1rem; height: 1rem; flex: none; fill: none; stroke: currentColor; stroke-width: 1.5; stroke-linecap: round; stroke-linejoin: round; }
    @media (min-width: 60rem) {
      ul { grid-template-columns: repeat(4, 1fr); }
      li, li:nth-child(-n + 2) { border-top: 0; }
      li + li { border-left: 1px solid rgb(255 255 255 / .16); }
      li:nth-child(odd) a { padding-left: var(--sp-4); }
      a { min-height: 5rem; padding: 0 var(--sp-4); gap: var(--sp-2); font-size: 1rem; }
      li:first-child a { padding-left: 0; }
    }
    @media (min-width: 75rem) { .flecha { display: block; } }
    @media (prefers-reduced-motion: no-preference) {
      a::before { transition: transform 180ms ease; }
      .flecha { transition: transform 180ms ease; }
      a:hover .flecha, a:focus-visible .flecha { transform: translateX(4px); }
      li { animation: entrada .55s cubic-bezier(.2, .7, .2, 1) both; animation-delay: calc(.35s + var(--i) * 70ms); }
    }
    @keyframes entrada { from { opacity: 0; transform: translateY(12px); } }
  `,
  template: `
    <ul class="rapidos" aria-label="Enlaces rápidos">
      @for (r of rapidos; track r.ruta; let i = $index) {
        <li [style.--i]="i">
          <a [routerLink]="r.ruta">
            <svg class="ico" viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path [attr.d]="r.icono" /></svg>
            <span class="nombre">{{ r.texto }}</span>
            <svg class="flecha" viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path d="M5 12h14M13 6l6 6-6 6" /></svg>
          </a>
        </li>
      }
    </ul>
  `,
})
export class PortadaAccesos {
  protected readonly rapidos = [
    { texto: 'Nóminas', ruta: '/nominas', icono: 'M9 11a3 3 0 1 0 0-6 3 3 0 0 0 0 6zM3.5 19c0-3 2.5-5 5.5-5s5.5 2 5.5 5M17 11a2.3 2.3 0 1 0 0-4.6M17.5 14c2 .3 3 1.8 3 5' },
    { texto: 'Presupuesto', ruta: '/transparencia/ordenanzas-y-presupuesto', icono: 'M4 9.5 12 5l8 4.5M6.5 11v6M10.5 11v6M13.5 11v6M17.5 11v6M4 19.5h16' },
    { texto: 'Rendición de cuentas', ruta: '/transparencia/rendicion-de-cuentas-cgr', icono: 'M7 3.5h7.5L19 8v12.5H7zM14.5 3.5V8H19M9.5 14.5l2 2 3.5-4' },
    { texto: 'Noticias', ruta: '/noticias', icono: 'M5 5h11v14H6.5A1.5 1.5 0 0 1 5 17.5zM16 9h3v8.5a1.5 1.5 0 0 1-3 0M8 9h5M8 12.5h5M8 15.5h3' },
  ];
}
