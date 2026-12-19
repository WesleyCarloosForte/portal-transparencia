namespace TransparenciaPuertoAdela.Contracts.Contenidos;

/// <summary>La clave y el grupo no se editan.</summary>
public sealed record ActualizarContenidoRequest(
    string? Categoria,
    string Titulo,
    string? Texto,
    string? Enlace,
    bool PendienteConfirmacion,
    int Orden,
    bool Visible,
    int VersionEsperada);
