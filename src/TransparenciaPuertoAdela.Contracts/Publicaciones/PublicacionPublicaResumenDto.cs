namespace TransparenciaPuertoAdela.Contracts.Publicaciones;

public sealed record PublicacionPublicaResumenDto(
    Guid Id,
    string SlugId,
    string Titulo,
    string? Resumen,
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
    IReadOnlyList<PublicacionLetraDto>? Letras = null);
