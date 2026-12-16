namespace TransparenciaPuertoAdela.Domain.Publicaciones;

/// <summary>
/// Filtro del listado admin. <c>SoloCreadoPor</c> limita a las fichas propias (responsable de area, D4);
/// nulo para roles con vista global.
/// </summary>
public sealed record FiltroPublicacionesAdmin(
    int Pagina = 1,
    int Tamano = 20,
    string? Estado = null,
    Guid? ModuloId = null,
    int? AnioPeriodo = null,
    string? Q = null,
    Guid? SoloCreadoPor = null);
