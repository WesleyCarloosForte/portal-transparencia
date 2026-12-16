namespace TransparenciaPuertoAdela.Contracts.Archivos;

/// <summary>Vista previa de un CSV para admin. Solo advierte de celdas con formula; no altera ni marca columnas.</summary>
public sealed record VistaPreviaCsvDto(
    Guid ArchivoId,
    string Codificacion,
    string Separador,
    IReadOnlyList<string> Encabezado,
    IReadOnlyList<IReadOnlyList<string>> Filas,
    bool AdvertenciaFormulas,
    int CeldasConFormula);
