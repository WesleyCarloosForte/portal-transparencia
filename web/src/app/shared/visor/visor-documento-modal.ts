import { DOCUMENT, NgComponentOutlet, NgTemplateOutlet } from '@angular/common';
import { ChangeDetectionStrategy, Component, DestroyRef, ElementRef, OnInit, Type, computed, inject, input, output, signal, viewChild } from '@angular/core';
import { BotonIcono } from '../ui/boton-icono';
import { tamanoLegible } from '../util/tamano';
import { ContextoVisor } from './contexto-visor';
import { RanuraControlesVisor } from './ranura-controles-visor';
import { CARGADORES_LECTOR, claveLector } from './selector-lector';

const FOCALIZABLES = 'a[href], button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), video[controls], [tabindex]:not([tabindex="-1"])';

/**
 * Modal único y reutilizable para ver documentos. Elige el lector según tipoValidado y lo carga de forma diferida.
 * Accesibilidad: role=dialog + aria-modal, título asociado, foco atrapado, Escape, retorno del foco al origen,
 * fondo inerte y sin scroll. "Descargar" y "Cerrar" siempre visibles.
 */
@Component({
  selector: 'app-visor-documento',
  imports: [NgComponentOutlet, NgTemplateOutlet, BotonIcono],
  providers: [RanuraControlesVisor],
  changeDetection: ChangeDetectionStrategy.OnPush,
  styles: `
    .fondo { position: fixed; inset: 0; z-index: 100; display: flex; align-items: center; justify-content: center; background: rgba(27, 39, 51, .72); padding: 1rem; animation: aparecer .15s ease-out; }
    .panel { position: relative; display: flex; flex-direction: column; width: min(72rem, 100%); height: min(52rem, 100%); max-height: 100%; background: var(--color-fondo); border-radius: 10px; box-shadow: 0 12px 40px rgba(0, 0, 0, .35); overflow: hidden; }
    .panel:focus { outline: none; }
    header { display: flex; align-items: center; gap: .25rem; height: 2.75rem; flex: none; padding: 0 .5rem 0 .875rem; background: var(--color-superficie); border-bottom: 1px solid var(--color-borde-suave); }
    h2 { flex: 1 1 auto; min-width: 0; margin: 0; font-size: .95rem; font-weight: 600; line-height: 1.2; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
    .meta { flex: none; margin: 0 .5rem 0 0; color: var(--color-texto-suave); font-size: .8rem; white-space: nowrap; }
    .controles { display: flex; align-items: center; gap: .125rem; flex: none; }
    .cuerpo { flex: 1; min-height: 0; min-width: 0; display: flex; flex-direction: column; overflow: hidden; }
    .cuerpo > * { flex: 1; min-height: 0; }
    @keyframes aparecer { from { opacity: 0; } to { opacity: 1; } }
    @media (prefers-reduced-motion: reduce) { .fondo { animation: none; } }
    @media (max-width: 40rem) {
      .fondo { padding: 0; }
      .panel { width: 100%; height: 100%; border-radius: 0; }
      .meta { display: none; }
      /* Barra flotante discreta sobre el borde inferior del documento: no le quita área. */
      .controles:not(:empty) { position: absolute; z-index: 2; left: 50%; bottom: .75rem; transform: translateX(-50%); max-width: calc(100% - 1rem); padding: .125rem .375rem;
        background: rgba(255, 255, 255, .96); border: 1px solid var(--color-borde-suave); border-radius: 999px; box-shadow: 0 2px 10px rgba(0, 0, 0, .25); }
    }
  `,
  template: `
    <div class="fondo" (click)="alClicFondo($event)">
      <div #panel class="panel" role="dialog" aria-modal="true" [attr.aria-labelledby]="idTitulo" [attr.aria-describedby]="idMeta" tabindex="-1">
        <header>
          <h2 [id]="idTitulo" [title]="contexto().nombre">{{ contexto().nombre }}</h2>
          <span class="meta" [id]="idMeta">{{ contexto().tipoValidado.toUpperCase() }} · {{ tamano() }}</span>
          <div class="controles" role="toolbar" aria-label="Controles del visor">
            @if (ranura.plantilla(); as controles) { <ng-container *ngTemplateOutlet="controles" /> }
          </div>
          <app-boton-icono icono="descargar" [etiqueta]="'Descargar ' + contexto().nombre" titulo="Descargar" [href]="contexto().urlDescarga" [descarga]="true" />
          <app-boton-icono icono="cerrar" etiqueta="Cerrar" (pulsado)="cerrar()" />
        </header>
        <div class="cuerpo">
          @if (lector(); as componente) {
            <ng-container *ngComponentOutlet="componente; inputs: { contexto: contexto() }" />
          } @else if (errorCarga()) {
            <div class="visor-estado" role="alert">
              <p class="alerta alerta-error">No se pudo cargar el visor. Verifique su conexión e intente nuevamente; también puede descargar el archivo.</p>
              <button type="button" class="btn btn-secundario" (click)="cargarLector()">Reintentar</button>
            </div>
          } @else {
            <p class="visor-estado" role="status">Cargando visor...</p>
          }
        </div>
      </div>
    </div>
  `,
})
export class VisorDocumentoModal implements OnInit {
  readonly contexto = input.required<ContextoVisor>();
  /** Elemento que abrió el modal; recibe el foco al cerrar (Safari no enfoca los botones al hacer clic). */
  readonly origen = input<HTMLElement | null>(null);
  readonly cerrado = output<void>();

  protected readonly ranura = inject(RanuraControlesVisor);
  private readonly doc = inject(DOCUMENT);
  private readonly panel = viewChild.required<ElementRef<HTMLElement>>('panel');
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  private static contador = 0;
  protected readonly idTitulo = `visor-titulo-${++VisorDocumentoModal.contador}`;
  protected readonly idMeta = `${this.idTitulo}-meta`;

  protected readonly lector = signal<Type<unknown> | null>(null);
  protected readonly errorCarga = signal(false);
  protected readonly tamano = computed(() => tamanoLegible(this.contexto().tamanoBytes));

  private readonly enfocadoAntes = this.doc.activeElement as HTMLElement | null;
  private cerrando = false;
  private readonly inertes: Element[] = [];
  private overflowPrevio = '';

  constructor() {
    const enfocar = (ev: FocusEvent) => {
      const p = this.panel().nativeElement;
      if (!p.contains(ev.target as Node)) p.focus();
    };
    // El teclado se escucha en el documento: si el foco se pierde (p. ej. un botón que se deshabilita), Escape y Tab siguen funcionando.
    const teclas = (ev: KeyboardEvent) => this.alTeclear(ev);
    this.doc.addEventListener('focusin', enfocar);
    this.doc.addEventListener('keydown', teclas);
    this.overflowPrevio = this.doc.documentElement.style.overflow;
    this.doc.documentElement.style.overflow = 'hidden';
    inject(DestroyRef).onDestroy(() => {
      this.doc.removeEventListener('focusin', enfocar);
      this.doc.removeEventListener('keydown', teclas);
      this.doc.documentElement.style.overflow = this.overflowPrevio;
      this.inertes.forEach((e) => e.removeAttribute('inert'));
      // El foco vuelve al botón que abrió el modal (si sigue en el documento).
      const destino = this.origen() ?? this.enfocadoAntes;
      if (destino && destino.isConnected) destino.focus();
    });
  }

  ngOnInit(): void {
    this.cargarLector();
    this.volverInerteElFondo();
    queueMicrotask(() => this.panel().nativeElement.focus());
  }

  protected cargarLector(): void {
    this.errorCarga.set(false);
    CARGADORES_LECTOR[claveLector(this.contexto().tipoValidado)]()
      .then((c) => this.lector.set(c))
      .catch(() => this.errorCarga.set(true));
  }

  protected cerrar(): void {
    if (this.cerrando) return;
    this.cerrando = true;
    this.cerrado.emit();
  }

  protected alClicFondo(ev: MouseEvent): void {
    if (ev.target === ev.currentTarget) this.cerrar();
  }

  protected alTeclear(ev: KeyboardEvent): void {
    if (ev.key === 'Escape') {
      ev.preventDefault();
      ev.stopPropagation();
      this.cerrar();
      return;
    }
    if (ev.key !== 'Tab') return;
    const panel = this.panel().nativeElement;
    const items = Array.from(panel.querySelectorAll<HTMLElement>(FOCALIZABLES)).filter((e) => !e.closest('[hidden]') && this.doc.defaultView?.getComputedStyle(e).visibility !== 'hidden');
    if (items.length === 0) { ev.preventDefault(); panel.focus(); return; }
    const primero = items[0];
    const ultimo = items[items.length - 1];
    const activo = this.doc.activeElement;
    if (!activo || !panel.contains(activo)) { ev.preventDefault(); (ev.shiftKey ? ultimo : primero).focus(); return; }
    if (ev.shiftKey && (activo === primero || activo === panel)) { ev.preventDefault(); ultimo.focus(); }
    else if (!ev.shiftKey && activo === ultimo) { ev.preventDefault(); primero.focus(); }
  }

  /** Marca como inerte todo lo que rodea al modal (hermanos de cada ancestro), para lectores de pantalla y teclado. */
  private volverInerteElFondo(): void {
    let nodo: Element | null = this.host.nativeElement;
    while (nodo && nodo !== this.doc.body) {
      const padre: Element | null = nodo.parentElement;
      padre?.querySelectorAll(':scope > *').forEach((h) => {
        if (h !== nodo && !h.hasAttribute('inert') && h.tagName !== 'SCRIPT') { h.setAttribute('inert', ''); this.inertes.push(h); }
      });
      nodo = padre;
    }
  }
}
