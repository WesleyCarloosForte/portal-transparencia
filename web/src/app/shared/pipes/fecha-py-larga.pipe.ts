import { Pipe, PipeTransform } from '@angular/core';

const FORMATO = new Intl.DateTimeFormat('es-PY', {
  day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit', hour12: false, timeZone: 'America/Asuncion',
});

/** Instante UTC en hora de Paraguay con año de 4 dígitos (dd/mm/aaaa hh:mm). Sin dato, un guion. */
@Pipe({ name: 'fechaPyLarga' })
export class FechaPyLargaPipe implements PipeTransform {
  transform(valor: string | null | undefined): string {
    if (!valor) return '-';
    const fecha = new Date(valor);
    return Number.isNaN(fecha.getTime()) ? '-' : FORMATO.format(fecha);
  }
}
