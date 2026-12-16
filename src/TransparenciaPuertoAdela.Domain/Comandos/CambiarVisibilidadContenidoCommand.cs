using TransparenciaPuertoAdela.Contracts.Contenidos;
using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Domain.Comandos;

public sealed class CambiarVisibilidadContenidoCommand(Guid actorId, string actorEmail, bool soloPropio, ContextoSolicitud contexto, Guid contenidoId, CambiarVisibilidadContenidoRequest solicitud)
    : ComandoActor(actorId, actorEmail, soloPropio, contexto)
{
    public Guid ContenidoId { get; } = contenidoId;
    public CambiarVisibilidadContenidoRequest Solicitud { get; } = solicitud;
    public Resultado<ContenidoDto>? Resultado { get; set; }
}
