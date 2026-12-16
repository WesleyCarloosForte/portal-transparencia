namespace TransparenciaPuertoAdela.Contracts.Modulos;

/// <summary>Modulo (apartado) del portal para administracion. <c>TokenConcurrencia</c> se devuelve como <c>versionEsperada</c> al editar.</summary>
public sealed record ModuloDto(
    Guid Id,
    Guid? ParentId,
    string Slug,
    string Nombre,
    string? Descripcion,
    int Orden,
    bool Visible,
    bool Activo,
    int TokenConcurrencia);
