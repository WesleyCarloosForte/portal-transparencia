namespace TransparenciaPuertoAdela.Domain.Archivos.Csv;

/// <summary>Separador y total de filas de datos de un CSV ya recorrido (se guardan en cache por huella SHA-256).</summary>
public sealed record MetadatosCsv(char Separador, long TotalFilas);
