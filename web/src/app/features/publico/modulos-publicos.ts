import { Injectable, computed, inject, signal } from '@angular/core';
import { ModuloPublico } from '../../shared/models/modulo-publico';
import { construirArbol } from '../../shared/util/arbol-modulos';
import { PublicoService } from './publico.service';

/**
 * Módulos públicos compartidos: una sola petición para cabecera, índice y listados. Si falla, `error` queda en true y
 * el siguiente `cargar()` la reintenta.
 */
@Injectable({ providedIn: 'root' })
export class ModulosPublicos {
  private readonly servicio = inject(PublicoService);
  private readonly lista = signal<ModuloPublico[]>([]);
  private pedida = false;

  readonly cargando = signal(false);
  readonly error = signal(false);
  readonly arbol = computed(() => construirArbol(this.lista()));

  cargar(): void {
    if (this.pedida) return;
    this.pedida = true;
    this.cargando.set(true);
    this.error.set(false);
    this.servicio.modulos().subscribe({
      next: (m) => { this.lista.set(Array.isArray(m) ? m : []); this.cargando.set(false); },
      error: () => { this.pedida = false; this.error.set(true); this.cargando.set(false); },
    });
  }
}
