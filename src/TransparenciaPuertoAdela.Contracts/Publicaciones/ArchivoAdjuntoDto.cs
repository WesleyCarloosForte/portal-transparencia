namespace TransparenciaPuertoAdela.Contracts.Publicaciones;

public sealed record ArchivoAdjuntoDto(
    Guid ArchivoId,
    int Orden,
    string? Etiqueta,
    string NombreEnPublicacion,
    string TipoValidado,
    long TamanoBytes,
    string Sha256);
