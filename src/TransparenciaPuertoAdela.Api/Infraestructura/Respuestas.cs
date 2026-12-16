using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Api.Infraestructura;

/// <summary>
/// Traduce resultados de casos de uso a respuestas HTTP (ProblemDetails en error) con un codigo estable
/// en <c>extensions.codigo</c> para que el frontend decida sin parsear mensajes.
/// </summary>
public static class Respuestas
{
    public static IResult AProblema<T>(Resultado<T> r)
    {
        var codigo = r.Codigo ?? CodigoPorDefecto(r.Estado);
        var ext = new Dictionary<string, object?> { ["codigo"] = codigo };
        return r.Estado switch
        {
            EstadoResultado.Invalido => Results.ValidationProblem(
                r.Errores?.ToDictionary(k => k.Key, k => k.Value) ?? new Dictionary<string, string[]>(),
                detail: r.Detalle, statusCode: StatusCodes.Status400BadRequest, title: "Solicitud invalida", extensions: ext),
            EstadoResultado.NoAutenticado => Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado", detail: r.Detalle, extensions: ext),
            EstadoResultado.Prohibido => Results.Problem(
                statusCode: StatusCodes.Status403Forbidden, title: "Prohibido", detail: r.Detalle, extensions: ext),
            EstadoResultado.NoEncontrado => Results.Problem(
                statusCode: StatusCodes.Status404NotFound, title: "No encontrado", detail: r.Detalle, extensions: ext),
            EstadoResultado.Conflicto => Results.Problem(
                statusCode: StatusCodes.Status409Conflict, title: "Conflicto", detail: r.Detalle, extensions: ext),
            EstadoResultado.DemasiadoGrande => Results.Problem(
                statusCode: StatusCodes.Status413PayloadTooLarge, title: "Archivo demasiado grande", detail: r.Detalle, extensions: ext),
            EstadoResultado.Bloqueado => Results.Problem(
                statusCode: StatusCodes.Status423Locked, title: "Cuenta bloqueada", detail: r.Detalle, extensions: ext),
            _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Error interno",
                extensions: new Dictionary<string, object?> { ["codigo"] = "error_interno" }),
        };
    }

    public static IResult Problema(int status, string titulo, string? detalle = null, string? codigo = null) =>
        Results.Problem(statusCode: status, title: titulo, detail: detalle,
            extensions: new Dictionary<string, object?> { ["codigo"] = codigo ?? CodigoPorStatus(status) });

    private static string CodigoPorDefecto(EstadoResultado e) => e switch
    {
        EstadoResultado.Invalido => "validacion",
        EstadoResultado.NoAutenticado => "no_autenticado",
        EstadoResultado.Prohibido => "prohibido",
        EstadoResultado.NoEncontrado => "no_encontrado",
        EstadoResultado.Conflicto => "conflicto",
        EstadoResultado.DemasiadoGrande => "archivo_demasiado_grande",
        EstadoResultado.Bloqueado => "cuenta_bloqueada",
        _ => "error",
    };

    private static string CodigoPorStatus(int s) => s switch
    {
        StatusCodes.Status400BadRequest => "validacion",
        StatusCodes.Status401Unauthorized => "no_autenticado",
        StatusCodes.Status403Forbidden => "prohibido",
        StatusCodes.Status404NotFound => "no_encontrado",
        StatusCodes.Status409Conflict => "conflicto",
        StatusCodes.Status413PayloadTooLarge => "archivo_demasiado_grande",
        _ => "error",
    };
}
