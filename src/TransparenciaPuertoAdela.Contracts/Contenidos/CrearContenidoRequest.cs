namespace TransparenciaPuertoAdela.Contracts.Contenidos;

public sealed record CrearContenidoRequest(
    string Clave,
    string Grupo,
    string? Categoria,
    string Titulo,
    string? Texto,
    string? Enlace,
    bool PendienteConfirmacion,
    int Orden,
    bool Visible = true);
