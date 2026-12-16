namespace TransparenciaPuertoAdela.Domain.Publicaciones;

public sealed record FiltroPublicacionesPublicas(
    int Pagina = 1,
    int Tamano = 20,
    string? ModuloSlug = null,
    string? TipoDocumento = null,
    int? AnioPeriodo = null,
    int? NumeroPeriodo = null,
    string? Dependencia = null,
    string? Q = null);
