namespace TransparenciaPuertoAdela.Contracts.Publicaciones;

public sealed record ArchivoPublicoDto(
    Guid ArchivoId,
    int Orden,
    string? Etiqueta,
    string Nombre,
    string TipoValidado,
    long TamanoBytes,
    string Sha256);
