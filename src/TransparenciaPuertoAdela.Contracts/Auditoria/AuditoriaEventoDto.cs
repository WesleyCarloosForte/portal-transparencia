namespace TransparenciaPuertoAdela.Contracts.Auditoria;

public sealed record AuditoriaEventoDto(
    long Id,
    DateTimeOffset OcurridoEnUtc,
    Guid? ActorId,
    string? ActorEmail,
    string Accion,
    string Resultado,
    string? Entidad,
    string? EntidadId,
    string? Ip,
    string? Detalle);
