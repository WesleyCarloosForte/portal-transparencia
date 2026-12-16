namespace TransparenciaPuertoAdela.Domain.Archivos.Csv;

/// <summary>Topes de la vista tabular publica (no afectan a la validacion de subida ni a la vista previa de administracion).</summary>
public sealed record LimitesVistaCsv(int MaxCaracteresCelda = 10_000, int MaxColumnas = 500)
{
    public static readonly LimitesVistaCsv PorDefecto = new();
}
