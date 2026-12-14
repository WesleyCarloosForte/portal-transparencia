using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Api.Infraestructura;

/// <summary>Traduce resultados de casos de uso a respuestas HTTP (ProblemDetails en error).</summary>
public static class Respuestas
{
    public static IResult AProblema<T>(Resultado<T> r) => r.Estado switch
    {
        EstadoResultado.Invalido => Results.ValidationProblem(
            r.Errores?.ToDictionary(k => k.Key, k => k.Value) ?? new Dictionary<string, string[]>(),
            detail: r.Detalle, statusCode: StatusCodes.Status400BadRequest, title: "Solicitud invalida"),
        EstadoResultado.NoAutenticado => Results.Problem(
            statusCode: StatusCodes.Status401Unauthorized, title: "No autenticado", detail: r.Detalle),
        EstadoResultado.Prohibido => Results.Problem(
            statusCode: StatusCodes.Status403Forbidden, title: "Prohibido", detail: r.Detalle),
        EstadoResultado.NoEncontrado => Results.Problem(
            statusCode: StatusCodes.Status404NotFound, title: "No encontrado", detail: r.Detalle),
        EstadoResultado.Conflicto => Results.Problem(
            statusCode: StatusCodes.Status409Conflict, title: "Conflicto", detail: r.Detalle),
        EstadoResultado.Bloqueado => Results.Problem(
            statusCode: StatusCodes.Status423Locked, title: "Cuenta bloqueada", detail: r.Detalle),
        _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Error interno"),
    };

    public static IResult Problema(int status, string titulo, string? detalle = null) =>
        Results.Problem(statusCode: status, title: titulo, detail: detalle);
}
