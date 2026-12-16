namespace TransparenciaPuertoAdela.Contracts.Publicaciones;

/// <summary>
/// Ficha admin: version de trabajo + historial. <c>TokenConcurrencia</c> se devuelve como <c>versionEsperada</c> en PUT y transiciones.
/// </summary>
public sealed record PublicacionDetalleDto(
    Guid Id,
    string SlugId,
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
    string Estado,
    int VersionActual,
    int? VersionPublicada,
    DateTimeOffset? PublicadoEnUtc,
    bool Activo,
    int TokenConcurrencia,
    Guid CreadoPor,
    Guid? EditadoPor,
    DateTimeOffset CreadoEnUtc,
    DateTimeOffset ActualizadoEnUtc,
    IReadOnlyList<ModuloReferenciaDto> Modulos,
    IReadOnlyList<ArchivoAdjuntoDto> Archivos,
    IReadOnlyList<RevisionDto> Revisiones);
