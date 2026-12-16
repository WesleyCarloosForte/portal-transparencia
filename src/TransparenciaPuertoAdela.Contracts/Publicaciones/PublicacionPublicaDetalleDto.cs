namespace TransparenciaPuertoAdela.Contracts.Publicaciones;

/// <summary>
/// Ficha publica desde el snapshot de la version publicada. <c>Estado</c>: "publicada" | "retirada".
/// Si es "retirada" la lista de archivos viene vacia y no hay descarga ni motivo.
/// </summary>
public sealed record PublicacionPublicaDetalleDto(
    Guid Id,
    string SlugId,
    string Estado,
    string Titulo,
    string? Resumen,
    string? Referencia,
    string? Procedencia,
    string? TipoDocumento,
    string? Dependencia,
    DateOnly? FechaDocumento,
    string? TipoPeriodo,
    int? AnioPeriodo,
    int? NumeroPeriodo,
    int Version,
    DateTimeOffset PublicadoEnUtc,
    IReadOnlyList<ModuloReferenciaDto> Modulos,
    IReadOnlyList<ArchivoPublicoDto> Archivos,
    IReadOnlyList<VersionPublicaDto> Historial);
