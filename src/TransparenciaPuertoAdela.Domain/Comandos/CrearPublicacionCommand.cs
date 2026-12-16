using TransparenciaPuertoAdela.Contracts.Publicaciones;
using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Domain.Comandos;

public sealed class CrearPublicacionCommand(Guid actorId, string actorEmail, bool soloPropio, ContextoSolicitud contexto, GuardarPublicacionRequest solicitud)
    : ComandoActor(actorId, actorEmail, soloPropio, contexto)
{
    public GuardarPublicacionRequest Solicitud { get; } = solicitud;
    public Resultado<PublicacionDetalleDto>? Resultado { get; set; }
}
