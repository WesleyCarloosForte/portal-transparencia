using Paramore.Brighter;
using TransparenciaPuertoAdela.Contracts.Admin;
using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Domain.Comandos;

public sealed class CrearUsuarioCommand(
    Guid actorId,
    string actorEmail,
    IReadOnlyList<string> rolesActor,
    CrearUsuarioRequest solicitud,
    ContextoSolicitud contexto) : Command(Id.Random())
{
    public Guid ActorId { get; } = actorId;
    public string ActorEmail { get; } = actorEmail;
    public IReadOnlyList<string> RolesActor { get; } = rolesActor;
    public CrearUsuarioRequest Solicitud { get; } = solicitud;
    public ContextoSolicitud Contexto { get; } = contexto;
    public Resultado<UsuarioDto>? Resultado { get; set; }
}
