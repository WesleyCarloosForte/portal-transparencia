namespace TransparenciaPuertoAdela.Contracts.Modulos;

/// <summary>Modulo visible para el publico (solo activos y visibles).</summary>
public sealed record ModuloPublicoDto(
    Guid Id,
    Guid? ParentId,
    string Slug,
    string Nombre,
    string? Descripcion,
    int Orden);
