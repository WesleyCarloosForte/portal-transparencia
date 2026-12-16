using Paramore.Brighter;
using TransparenciaPuertoAdela.Contracts.Auth;
using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Domain.Comandos;

public sealed class ConfigurarMfaCommand(Guid actorId, ContextoSolicitud contexto) : Command(Id.Random())
{
    public Guid ActorId { get; } = actorId;
    public ContextoSolicitud Contexto { get; } = contexto;
    public Resultado<MfaConfigurarResponse>? Resultado { get; set; }
}
