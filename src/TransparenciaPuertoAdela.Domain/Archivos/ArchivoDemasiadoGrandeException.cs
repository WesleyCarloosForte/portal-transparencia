namespace TransparenciaPuertoAdela.Domain.Archivos;

/// <summary>El contenido supera el tope de tamano (413).</summary>
public sealed class ArchivoDemasiadoGrandeException(long maximo)
    : Exception($"El archivo supera el maximo de {maximo} bytes.")
{
    public long Maximo { get; } = maximo;
}
