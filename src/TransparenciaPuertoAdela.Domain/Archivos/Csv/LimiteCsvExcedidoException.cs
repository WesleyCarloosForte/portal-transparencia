namespace TransparenciaPuertoAdela.Domain.Archivos.Csv;

/// <summary>Una fila del CSV tiene mas columnas que el tope de la vista tabular. No hereda de FormatException a proposito.</summary>
public sealed class LimiteCsvExcedidoException(int maxColumnas)
    : InvalidOperationException($"El CSV tiene mas de {maxColumnas} columnas.")
{
    public int MaxColumnas { get; } = maxColumnas;
}
