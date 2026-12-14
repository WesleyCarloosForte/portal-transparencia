namespace TransparenciaPuertoAdela.Domain.Comandos;

/// <summary>Datos de la solicitud para auditoria (no incluye secretos).</summary>
public sealed record ContextoSolicitud(string? Ip, string? UserAgent);
