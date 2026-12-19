namespace TransparenciaPuertoAdela.Contracts.Modulos;

/// <summary>
/// Modulo visible para el publico (solo activos y visibles). <c>ParentId</c> es el ancestro publico mas cercano (nulo si el
/// padre real esta oculto o archivado y no hay otro ancestro publico). <c>TotalPublicaciones</c>: publicaciones publicas
/// distintas del modulo y de sus descendientes publicos; coincide con el total del listado filtrado por su slug.
/// </summary>
public sealed record ModuloPublicoDto(
    Guid Id,
    Guid? ParentId,
    string Slug,
    string Nombre,
    string? Descripcion,
    int Orden,
    int TotalPublicaciones,
    IReadOnlyList<ModuloLetraPublicaDto>? Letras = null);
