namespace TransparenciaPuertoAdela.Contracts.Publicaciones;

/// <summary>Fila del listado admin. <c>Estado</c>: draft | in_review | approved | rejected | published | archived.</summary>
public sealed record PublicacionResumenDto(
    Guid Id,
    string SlugId,
    string Titulo,
    string? TipoDocumento,
    string? Dependencia,
    string Estado,
    int VersionActual,
    int? VersionPublicada,
    string? TipoPeriodo,
    int? AnioPeriodo,
    int? NumeroPeriodo,
    DateTimeOffset? PublicadoEnUtc,
    bool Activo,
    int TokenConcurrencia,
    DateTimeOffset ActualizadoEnUtc);
