import { HttpErrorResponse } from '@angular/common/http';
import { codigoDeError, mensajeDeError } from './mensaje-de-error';

function errorHttp(status: number, error: unknown): HttpErrorResponse {
  return new HttpErrorResponse({ status, statusText: 'Error', error });
}

describe('codigoDeError', () => {
  it('devuelve null cuando no es HttpErrorResponse o no tiene codigo', () => {
    expect(codigoDeError(new Error('x'))).toBeNull();
    expect(codigoDeError(errorHttp(400, null))).toBeNull();
    expect(codigoDeError(errorHttp(400, { detail: 'sin codigo' }))).toBeNull();
  });

  it('lee codigo en la raiz del ProblemDetails', () => {
    expect(codigoDeError(errorHttp(409, { status: 409, codigo: 'version_desactualizada' }))).toBe('version_desactualizada');
  });

  it('soporta extensions.codigo como respaldo', () => {
    expect(codigoDeError(errorHttp(400, { extensions: { codigo: 'codificacion_no_confirmada' } }))).toBe('codificacion_no_confirmada');
  });

  it('soporta cuerpo JSON serializado como texto', () => {
    expect(codigoDeError(errorHttp(429, '{"codigo":"limite_peticiones"}'))).toBe('limite_peticiones');
  });
});

describe('mensajeDeError por codigo', () => {
  it('traduce los codigos 400 y conserva union de errors en validacion', () => {
    expect(mensajeDeError(errorHttp(400, { codigo: 'codificacion_no_confirmada' }))).toContain('Windows-1252');
    expect(mensajeDeError(errorHttp(400, { codigo: 'archivo_invalido', errors: { archivo: ['Firma inválida.'] } }))).toContain('Firma inválida.');
    expect(mensajeDeError(errorHttp(400, { codigo: 'archivo_invalido' }))).toContain('El archivo no es válido');
    expect(mensajeDeError(errorHttp(400, { codigo: 'csrf_invalido' }))).toContain('CSRF');
    expect(
      mensajeDeError(
        errorHttp(400, {
          codigo: 'validacion',
          errors: { titulo: ['El título es obligatorio.'], anioPeriodo: ['El año debe ser mayor a cero.'] },
        }),
      ),
    ).toBe('El título es obligatorio. El año debe ser mayor a cero.');
  });

  it('distingue todos los codigos 409', () => {
    const casos: [string, string][] = [
      ['version_desactualizada', 'Recargue la versión vigente sin perder lo que escribió'],
      ['transicion_invalida', 'estado actual'],
      ['estado_terminal', 'archivada'],
      ['trabajo_abierto', 'versión de trabajo abierta'],
      ['ciclo_modulos', 'ciclo'],
      ['ya_archivado', 'ya fue archivado'],
      ['slug_duplicado', 'identificador'],
      ['conflicto', 'Alguien modificó'],
    ];
    for (const [codigo, esperado] of casos) {
      expect(mensajeDeError(errorHttp(409, { codigo }))).toContain(esperado);
    }
  });

  it('traduce 413 archivo_demasiado_grande y 429 limite_peticiones', () => {
    expect(mensajeDeError(errorHttp(413, { codigo: 'archivo_demasiado_grande' }))).toContain('200 MB');
    expect(mensajeDeError(errorHttp(429, { codigo: 'limite_peticiones' }))).toContain('Demasiados intentos');
  });
});
