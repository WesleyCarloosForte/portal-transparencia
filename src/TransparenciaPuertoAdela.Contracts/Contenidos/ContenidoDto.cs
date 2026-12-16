namespace TransparenciaPuertoAdela.Contracts.Contenidos;

/// <summary>Contenido institucional para administracion. <c>TokenConcurrencia</c> se devuelve como <c>versionEsperada</c> al editar.</summary>
public sealed record ContenidoDto(
    Guid Id,
    string Clave,
    string Grupo,
    string? Categoria,
    string Titulo,
    string Texto,
    string? Enlace,
    bool PendienteConfirmacion,
    int Orden,
    bool Visible,
    int TokenConcurrencia,
    DateTimeOffset EditadoEnUtc,
    Guid EditadoPor);
