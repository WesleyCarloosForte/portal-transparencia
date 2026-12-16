import { Pipe, PipeTransform } from '@angular/core';

const FORMATO = new Intl.DateTimeFormat('es-PY', {
  dateStyle: 'short',
  timeStyle: 'medium',
  timeZone: 'America/Asuncion',
});

/** Muestra un instante UTC (ISO 8601) en hora de Paraguay (America/Asuncion). Sin dato, muestra un guion. */
@Pipe({ name: 'fechaPy' })
export class FechaPyPipe implements PipeTransform {
  transform(valor: string | null | undefined): string {
    if (!valor) return '-';
    const fecha = new Date(valor);
    return Number.isNaN(fecha.getTime()) ? '-' : FORMATO.format(fecha);
  }
}
