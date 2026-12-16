using TransparenciaPuertoAdela.Contracts.Contenidos;
using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Domain.Comandos;

public sealed class CrearContenidoCommand(Guid actorId, string actorEmail, bool soloPropio, ContextoSolicitud contexto, CrearContenidoRequest solicitud)
    : ComandoActor(actorId, actorEmail, soloPropio, contexto)
{
    public CrearContenidoRequest Solicitud { get; } = solicitud;
    public Resultado<ContenidoDto>? Resultado { get; set; }
}
