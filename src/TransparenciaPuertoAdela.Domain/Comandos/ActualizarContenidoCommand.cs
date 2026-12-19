using TransparenciaPuertoAdela.Contracts.Contenidos;
using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Domain.Comandos;

public sealed class ActualizarContenidoCommand(Guid actorId, string actorEmail, bool soloPropio, ContextoSolicitud contexto, Guid contenidoId, ActualizarContenidoRequest solicitud)
    : ComandoActor(actorId, actorEmail, soloPropio, contexto)
{
    public Guid ContenidoId { get; } = contenidoId;
    public ActualizarContenidoRequest Solicitud { get; } = solicitud;
    public Resultado<ContenidoDto>? Resultado { get; set; }
}
