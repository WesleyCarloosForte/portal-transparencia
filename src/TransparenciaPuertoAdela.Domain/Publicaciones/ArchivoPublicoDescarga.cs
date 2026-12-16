namespace TransparenciaPuertoAdela.Domain.Publicaciones;

public sealed record ArchivoPublicoDescarga(
    string StorageKey, string NombreEnPublicacion, string MimeType, string Sha256, string TipoValidado, string? Codificacion,
    long TamanoBytes);
