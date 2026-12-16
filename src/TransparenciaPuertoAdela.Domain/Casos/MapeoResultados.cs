using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Domain.Comandos;
using TransparenciaPuertoAdela.Domain.Comunes;
using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Domain.Casos;

internal static class MapeoResultados
{
    /// <summary>Validacion -> 400; el resto de errores de regla (version vieja, transicion, ciclo) -> 409.</summary>
    public static Resultado<T> AResultado<T>(this ErrorDominio e) => e.Codigo.Es400()
        ? Resultado<T>.Falla(EstadoResultado.Invalido, e.Mensaje, e.Campos, e.Codigo.Texto())
        : Resultado<T>.Falla(EstadoResultado.Conflicto, e.Mensaje, codigo: e.Codigo.Texto());

    /// <summary>409 que no viene de una regla de dominio (token perdido en BD, slug repetido).</summary>
    public static Resultado<T> Conflicto<T>(string detalle, string codigo = "conflicto") =>
        Resultado<T>.Falla(EstadoResultado.Conflicto, detalle, codigo: codigo);

    public static Resultado<T> NoEncontrado<T>(string detalle) =>
        Resultado<T>.Falla(EstadoResultado.NoEncontrado, detalle, codigo: "no_encontrado");

    public static Resultado<T> Invalido<T>(string campo, string mensaje, string codigo = "validacion") => Resultado<T>.Falla(
        EstadoResultado.Invalido, "Datos invalidos.", new Dictionary<string, string[]> { [campo] = [mensaje] }, codigo);

    /// <summary>Evento de auditoria sin contenido de archivos ni datos de la nomina: solo ids y estados.</summary>
    public static AuditoriaEvento Auditar(ComandoActor c, string accion, string entidad, Guid entidadId, string? detalle) => new()
    {
        ActorId = c.ActorId,
        ActorEmail = c.ActorEmail,
        Accion = accion,
        Resultado = ResultadoAuditoria.Ok,
        Entidad = entidad,
        EntidadId = entidadId.ToString(),
        Ip = c.Contexto.Ip,
        UserAgent = c.Contexto.UserAgent,
        Detalle = detalle,
    };
}
