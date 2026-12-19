using Paramore.Brighter;
using TransparenciaPuertoAdela.Api.Infraestructura;
using TransparenciaPuertoAdela.Contracts.Contenidos;
using TransparenciaPuertoAdela.Contracts.Seguridad;
using TransparenciaPuertoAdela.Domain.Casos;
using TransparenciaPuertoAdela.Domain.Comandos;
using TransparenciaPuertoAdela.Domain.Comunes;
using TransparenciaPuertoAdela.Domain.Contenidos;

namespace TransparenciaPuertoAdela.Api.Endpoints;

/// <summary>Panel de contenidos institucionales. Sin borrado fisico: se oculta con la visibilidad.</summary>
public static class AdminContenidosEndpoints
{
    public static void MapAdminContenidos(this RouteGroupBuilder api)
    {
        var g = api.MapGroup("/admin/contenidos");

        g.MapGet("", async (IContenidoRepositorio repo, CancellationToken ct, string? grupo = null) =>
        {
            if (grupo is not null && !GruposContenido.EsValido(grupo))
            {
                return Respuestas.Problema(StatusCodes.Status400BadRequest, "Grupo invalido");
            }

            return Results.Ok((await repo.ListarAsync(grupo, ct)).Select(ContenidoMapeo.ADto).ToList());
        }).RequireAuthorization(Permisos.ContenidosRead);

        g.MapPost("", async (CrearContenidoRequest body, HttpContext ctx, IAmACommandProcessor cp, CancellationToken ct) =>
        {
            if (ctx.User.ObtenerUsuarioId() is not { } actor)
            {
                return Respuestas.Problema(StatusCodes.Status401Unauthorized, "No autenticado");
            }

            var cmd = new CrearContenidoCommand(actor, ctx.User.ObtenerEmail() ?? string.Empty,
                Alcance.SoloPropio(ctx.User.ObtenerRoles()), ctx.ObtenerContexto(), body);
            await cp.SendAsync(cmd, cancellationToken: ct);
            return cmd.Resultado!.EsOk
                ? Results.Json(cmd.Resultado.Valor, statusCode: StatusCodes.Status201Created)
                : Respuestas.AProblema(cmd.Resultado);
        }).RequireAuthorization(Permisos.ContenidosWrite);

        g.MapPut("/{id:guid}", async (Guid id, ActualizarContenidoRequest body, HttpContext ctx, IAmACommandProcessor cp, CancellationToken ct) =>
        {
            if (ctx.User.ObtenerUsuarioId() is not { } actor)
            {
                return Respuestas.Problema(StatusCodes.Status401Unauthorized, "No autenticado");
            }

            var cmd = new ActualizarContenidoCommand(actor, ctx.User.ObtenerEmail() ?? string.Empty,
                Alcance.SoloPropio(ctx.User.ObtenerRoles()), ctx.ObtenerContexto(), id, body);
            await cp.SendAsync(cmd, cancellationToken: ct);
            return cmd.Resultado!.EsOk ? Results.Ok(cmd.Resultado.Valor) : Respuestas.AProblema(cmd.Resultado);
        }).RequireAuthorization(Permisos.ContenidosWrite);

        g.MapPost("/{id:guid}/visibilidad", async (Guid id, CambiarVisibilidadContenidoRequest body, HttpContext ctx, IAmACommandProcessor cp, CancellationToken ct) =>
        {
            if (ctx.User.ObtenerUsuarioId() is not { } actor)
            {
                return Respuestas.Problema(StatusCodes.Status401Unauthorized, "No autenticado");
            }

            var cmd = new CambiarVisibilidadContenidoCommand(actor, ctx.User.ObtenerEmail() ?? string.Empty,
                Alcance.SoloPropio(ctx.User.ObtenerRoles()), ctx.ObtenerContexto(), id, body);
            await cp.SendAsync(cmd, cancellationToken: ct);
            return cmd.Resultado!.EsOk ? Results.Ok(cmd.Resultado.Valor) : Respuestas.AProblema(cmd.Resultado);
        }).RequireAuthorization(Permisos.ContenidosWrite);
    }
}
