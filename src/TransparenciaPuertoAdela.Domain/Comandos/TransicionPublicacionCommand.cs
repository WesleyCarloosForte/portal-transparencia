using TransparenciaPuertoAdela.Contracts.Publicaciones;
using TransparenciaPuertoAdela.Domain.Publicaciones;
using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Domain.Comandos;

/// <summary>Transicion de estado de una ficha. El permiso lo exige el endpoint segun la accion.</summary>
public sealed class TransicionPublicacionCommand(
    Guid actorId, string actorEmail, bool soloPropio, ContextoSolicitud contexto,
    Guid publicacionId, AccionPublicacion accion, int versionEsperada, string? motivo)
    : ComandoActor(actorId, actorEmail, soloPropio, contexto)
{
    public Guid PublicacionId { get; } = publicacionId;
    public AccionPublicacion Accion { get; } = accion;
    public int VersionEsperada { get; } = versionEsperada;
    public string? Motivo { get; } = motivo;
    public Resultado<PublicacionDetalleDto>? Resultado { get; set; }
}
