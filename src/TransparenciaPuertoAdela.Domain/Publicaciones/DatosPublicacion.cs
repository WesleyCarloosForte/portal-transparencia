namespace TransparenciaPuertoAdela.Domain.Publicaciones;

/// <summary>Metadatos editables de la version de trabajo.</summary>
public sealed record DatosPublicacion(
    string Titulo,
    string? Resumen,
    string? Referencia,
    string? Procedencia,
    string? TipoDocumento,
    string? Dependencia,
    DateOnly? FechaDocumento,
    string? TipoPeriodo,
    int? AnioPeriodo,
    int? NumeroPeriodo);
