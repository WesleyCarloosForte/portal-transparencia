namespace TransparenciaPuertoAdela.Contracts.Modulos;

/// <summary>Si <c>Slug</c> es nulo se genera desde el nombre.</summary>
public sealed record CrearModuloRequest(
    Guid? ParentId,
    string? Slug,
    string Nombre,
    string? Descripcion,
    int Orden,
    bool Visible = true);
