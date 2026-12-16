import { Pipe, PipeTransform } from '@angular/core';

/** Fecha de documento (yyyy-MM-dd, sin hora ni zona): se formatea como texto para no correr el día por la zona horaria. */
@Pipe({ name: 'fechaDocumento' })
export class FechaDocumentoPipe implements PipeTransform {
  transform(valor: string | null | undefined): string {
    const m = /^(\d{4})-(\d{2})-(\d{2})/.exec(valor ?? '');
    return m ? `${m[3]}/${m[2]}/${m[1]}` : '-';
  }
}
