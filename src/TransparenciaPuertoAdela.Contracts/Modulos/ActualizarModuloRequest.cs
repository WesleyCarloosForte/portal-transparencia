namespace TransparenciaPuertoAdela.Contracts.Modulos;

public sealed record ActualizarModuloRequest(
    Guid? ParentId,
    string Slug,
    string Nombre,
    string? Descripcion,
    int Orden,
    bool Visible,
    int VersionEsperada);
