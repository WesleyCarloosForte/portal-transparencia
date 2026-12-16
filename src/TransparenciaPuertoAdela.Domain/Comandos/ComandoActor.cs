using Paramore.Brighter;

namespace TransparenciaPuertoAdela.Domain.Comandos;

/// <summary>Base de los comandos administrativos: quien actua, su alcance de datos y el contexto de la solicitud.</summary>
public abstract class ComandoActor(Guid actorId, string actorEmail, bool soloPropio, ContextoSolicitud contexto)
    : Command(Id.Random())
{
    public Guid ActorId { get; } = actorId;
    public string ActorEmail { get; } = actorEmail;

    /// <summary>Responsable de area: lo ajeno responde NoEncontrado.</summary>
    public bool SoloPropio { get; } = soloPropio;

    public ContextoSolicitud Contexto { get; } = contexto;
}
