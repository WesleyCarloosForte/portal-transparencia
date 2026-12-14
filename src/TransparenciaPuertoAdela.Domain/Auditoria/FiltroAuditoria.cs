namespace TransparenciaPuertoAdela.Domain.Auditoria;

public sealed record FiltroAuditoria(
    int Pagina,
    int Tamano,
    string? Accion = null,
    string? Actor = null,
    string? Resultado = null,
    DateTimeOffset? Desde = null,
    DateTimeOffset? Hasta = null);
