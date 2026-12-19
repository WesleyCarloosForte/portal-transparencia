import { signal } from '@angular/core';
import { mensajeDeError } from '../../core/http/mensaje-de-error';
import { ContenidoPublico } from '../../shared/models/contenido-publico';
import { ContenidosPublicosService, GrupoContenido } from './contenidos-publicos.service';

/** Estado de carga de un grupo de contenidos: lista ordenada, cargando y mensaje de error. Cada consumidor falla por separado. */
export class CargaContenidos {
  readonly items = signal<ContenidoPublico[]>([]);
  readonly cargando = signal(true);
  readonly error = signal<string | null>(null);

  constructor(
    private readonly servicio: ContenidosPublicosService,
    private readonly grupo: GrupoContenido,
    private readonly mensajeError: string,
  ) {}

  cargar(): void {
    this.cargando.set(true);
    this.error.set(null);
    this.servicio.listar(this.grupo).subscribe({
      next: (d) => {
        this.items.set([...d].sort((a, b) => a.orden - b.orden));
        this.cargando.set(false);
      },
      error: (e) => {
        this.error.set(mensajeDeError(e, this.mensajeError));
        this.cargando.set(false);
      },
    });
  }
}
