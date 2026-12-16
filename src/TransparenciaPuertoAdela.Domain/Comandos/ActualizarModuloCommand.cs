using TransparenciaPuertoAdela.Contracts.Modulos;
using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Domain.Comandos;

public sealed class ActualizarModuloCommand(Guid actorId, string actorEmail, bool soloPropio, ContextoSolicitud contexto, Guid moduloId, ActualizarModuloRequest solicitud)
    : ComandoActor(actorId, actorEmail, soloPropio, contexto)
{
    public Guid ModuloId { get; } = moduloId;
    public ActualizarModuloRequest Solicitud { get; } = solicitud;
    public Resultado<ModuloDto>? Resultado { get; set; }
}
