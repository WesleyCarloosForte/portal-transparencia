using TransparenciaPuertoAdela.Contracts.Archivos;
using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Domain.Comandos;

/// <summary>Carga de un archivo. El contenido nunca va a logs ni a auditoria.</summary>
public sealed class SubirArchivoCommand(
    Guid actorId, string actorEmail, bool soloPropio, ContextoSolicitud contexto,
    Stream contenido, string nombreOriginal, string? codificacion, bool confirmarCodificacion, string? separador)
    : ComandoActor(actorId, actorEmail, soloPropio, contexto)
{
    public Stream Contenido { get; } = contenido;
    public string NombreOriginal { get; } = nombreOriginal;
    public string? Codificacion { get; } = codificacion;
    public bool ConfirmarCodificacion { get; } = confirmarCodificacion;
    public string? Separador { get; } = separador;
    public Resultado<ArchivoDto>? Resultado { get; set; }
}
