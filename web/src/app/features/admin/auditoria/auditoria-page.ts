import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { mensajeDeError } from '../../../core/http/mensaje-de-error';
import { PagedResult } from '../../../shared/models/paged-result';
import { FechaPyPipe } from '../../../shared/pipes/fecha-py.pipe';
import { Paginador } from '../../../shared/ui/paginador';
import { AuditoriaService } from './auditoria.service';
import { EventoAuditoria } from './evento-auditoria';

const TAMANO = 25;

@Component({
  selector: 'app-auditoria-page',
  imports: [Paginador, FechaPyPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h1>Auditoría</h1>
    <p class="ayuda">Fechas en hora de Paraguay (America/Asuncion).</p>
    @if (error()) { <p class="alerta alerta-error" id="error-auditoria" role="alert" tabindex="-1">{{ error() }}</p> }
    @if (cargando()) {
      <p role="status">Cargando...</p>
    } @else if (datos(); as d) {
      @if (d.items.length === 0) {
        <p>No hay eventos registrados.</p>
      } @else {
        <div class="tabla-scroll" tabindex="0" role="region" aria-label="Tabla de eventos de auditoría">
          <table>
            <caption class="solo-lectores">Eventos de auditoría</caption>
            <thead><tr><th scope="col">Fecha</th><th scope="col">Actor</th><th scope="col">Acción</th><th scope="col">Recurso</th><th scope="col">Resultado</th></tr></thead>
            <tbody>
              @for (e of d.items; track e.id) {
                <tr>
                  <td>{{ e.fechaUtc | fechaPy }}</td>
                  <td>{{ e.actor || '-' }}</td>
                  <td>{{ e.accion || '-' }}</td>
                  <td>{{ e.recurso || '-' }}</td>
                  <td>{{ e.resultado || '-' }}</td>
                </tr>
              }
            </tbody>
          </table>
        </div>
        <app-paginador [pagina]="d.pagina" [tamano]="d.tamano" [total]="d.total" (cambiar)="cargar($event)" />
      }
    }
  `,
})
export class AuditoriaPage implements OnInit {
  private readonly servicio = inject(AuditoriaService);
  protected readonly datos = signal<PagedResult<EventoAuditoria> | null>(null);
  protected readonly cargando = signal(false);
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.cargar(1);
  }

  protected cargar(pagina: number): void {
    this.cargando.set(true);
    this.error.set(null);
    this.servicio.listar(pagina, TAMANO).subscribe({
      next: (d) => { this.datos.set(d); this.cargando.set(false); },
      error: (e) => {
        this.cargando.set(false);
        this.error.set(mensajeDeError(e));
        setTimeout(() => document.getElementById('error-auditoria')?.focus());
      },
    });
  }
}
