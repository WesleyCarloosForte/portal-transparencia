namespace TransparenciaPuertoAdela.Contracts.Contenidos;

/// <summary>Contenido institucional visible para el publico. Un pendiente sin texto llega con texto vacio y <c>PendienteConfirmacion</c> en true.</summary>
public sealed record ContenidoPublicoDto(
    string Clave,
    string Grupo,
    string? Categoria,
    string Titulo,
    string Texto,
    string? Enlace,
    bool PendienteConfirmacion,
    int Orden);
