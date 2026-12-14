namespace TransparenciaPuertoAdela.Domain.Auditoria;

/// <summary>Evento de auditoria inmutable (solo insercion). Nunca contiene secretos ni tokens.</summary>
public sealed class AuditoriaEvento
{
    public long Id { get; set; }
    public DateTimeOffset OcurridoEnUtc { get; set; }
    public Guid? ActorId { get; set; }
    public string? ActorEmail { get; set; }
    public string Accion { get; set; } = string.Empty;
    public string Resultado { get; set; } = ResultadoAuditoria.Ok;
    public string? Entidad { get; set; }
    public string? EntidadId { get; set; }
    public string? Ip { get; set; }
    public string? UserAgent { get; set; }
    public string? Detalle { get; set; }
}
