using Paramore.Brighter;
using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Domain.Comandos;

public sealed class CerrarSesionCommand(Guid? actorId, string? actorEmail, ContextoSolicitud contexto) : Command(Id.Random())
{
    public Guid? ActorId { get; } = actorId;
    public string? ActorEmail { get; } = actorEmail;
    public ContextoSolicitud Contexto { get; } = contexto;
    public Resultado<SinValor>? Resultado { get; set; }
}
