using TransparenciaPuertoAdela.Contracts.Modulos;
using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Domain.Comandos;

public sealed class CrearModuloCommand(Guid actorId, string actorEmail, bool soloPropio, ContextoSolicitud contexto, CrearModuloRequest solicitud)
    : ComandoActor(actorId, actorEmail, soloPropio, contexto)
{
    public CrearModuloRequest Solicitud { get; } = solicitud;
    public Resultado<ModuloDto>? Resultado { get; set; }
}
