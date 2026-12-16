using Paramore.Brighter;
using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Domain.Comandos;

public sealed class ActivarMfaCommand(Guid actorId, string? codigo, ContextoSolicitud contexto) : Command(Id.Random())
{
    public Guid ActorId { get; } = actorId;
    public string? Codigo { get; } = codigo;
    public ContextoSolicitud Contexto { get; } = contexto;
    public Resultado<SinValor>? Resultado { get; set; }
}
