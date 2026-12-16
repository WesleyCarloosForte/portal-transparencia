namespace TransparenciaPuertoAdela.Domain.Comunes;

/// <summary>
/// La fila fue modificada por otra transaccion (token de concurrencia). Los casos de uso la traducen a 409.
/// No es un error del sistema: es el resultado esperado de perder una carrera.
/// </summary>
public sealed class ConflictoConcurrenciaException(string mensaje, Exception? interna = null)
    : Exception(mensaje, interna);
