namespace TransparenciaPuertoAdela.Contracts.Archivos;

/// <summary>Metadatos de un archivo cargado. No expone la clave de almacenamiento.</summary>
public sealed record ArchivoDto(
    Guid Id,
    string Sha256,
    string NombreOriginal,
    string MimeType,
    string TipoValidado,
    long TamanoBytes,
    string? Codificacion,
    string ScanStatus,
    DateTimeOffset CreadoEnUtc);
