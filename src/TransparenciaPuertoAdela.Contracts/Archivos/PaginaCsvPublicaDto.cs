namespace TransparenciaPuertoAdela.Contracts.Archivos;

/// <summary>Pagina de un CSV publicado. Valores tal cual estan en el archivo (sin recortar columnas ni normalizar).</summary>
public sealed record PaginaCsvPublicaDto(
    Guid ArchivoId,
    string Codificacion,
    string Separador,
    IReadOnlyList<string> Encabezados,
    IReadOnlyList<IReadOnlyList<string>> Filas,
    int Pagina,
    int Tamano,
    long TotalFilas,
    int TotalPaginas);
