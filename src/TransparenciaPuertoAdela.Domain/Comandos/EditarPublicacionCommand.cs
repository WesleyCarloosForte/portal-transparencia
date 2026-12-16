using TransparenciaPuertoAdela.Contracts.Publicaciones;
using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Domain.Comandos;

public sealed class EditarPublicacionCommand(Guid actorId, string actorEmail, bool soloPropio, ContextoSolicitud contexto, Guid publicacionId, GuardarPublicacionRequest solicitud)
    : ComandoActor(actorId, actorEmail, soloPropio, contexto)
{
    public Guid PublicacionId { get; } = publicacionId;
    public GuardarPublicacionRequest Solicitud { get; } = solicitud;
    public Resultado<PublicacionDetalleDto>? Resultado { get; set; }
}
