namespace TransparenciaPuertoAdela.Domain.Publicaciones;

public sealed record SnapshotArchivo(
    Guid ArchivoId,
    int Orden,
    string? Etiqueta,
    string NombreEnPublicacion,
    string TipoValidado,
    long TamanoBytes,
    string Sha256);
