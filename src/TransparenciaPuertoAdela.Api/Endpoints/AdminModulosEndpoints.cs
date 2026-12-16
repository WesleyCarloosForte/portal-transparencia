using Paramore.Brighter;
using TransparenciaPuertoAdela.Api.Infraestructura;
using TransparenciaPuertoAdela.Contracts.Modulos;
using TransparenciaPuertoAdela.Contracts.Seguridad;
using TransparenciaPuertoAdela.Domain.Casos;
using TransparenciaPuertoAdela.Domain.Comandos;
using TransparenciaPuertoAdela.Domain.Comunes;
using TransparenciaPuertoAdela.Domain.Modulos;

namespace TransparenciaPuertoAdela.Api.Endpoints;

public static class AdminModulosEndpoints
{
    public static void MapAdminModulos(this RouteGroupBuilder api)
    {
        var g = api.MapGroup("/admin/modulos");

        g.MapGet("", async (IModuloRepositorio repo, CancellationToken ct, bool incluirInactivos = false) =>
            Results.Ok((await repo.ListarAsync(incluirInactivos, ct)).Select(ModuloMapeo.ADto).ToList()))
            .RequireAuthorization(Permisos.ModulesRead);

        g.MapPost("", async (CrearModuloRequest body, HttpContext ctx, IAmACommandProcessor cp, CancellationToken ct) =>
        {
            if (ctx.User.ObtenerUsuarioId() is not { } actor)
            {
                return Respuestas.Problema(StatusCodes.Status401Unauthorized, "No autenticado");
            }

            var cmd = new CrearModuloCommand(actor, ctx.User.ObtenerEmail() ?? string.Empty,
                Alcance.SoloPropio(ctx.User.ObtenerRoles()), ctx.ObtenerContexto(), body);
            await cp.SendAsync(cmd, cancellationToken: ct);
            return cmd.Resultado!.EsOk
                ? Results.Json(cmd.Resultado.Valor, statusCode: StatusCodes.Status201Created)
                : Respuestas.AProblema(cmd.Resultado);
        }).RequireAuthorization(Permisos.ModulesWrite);

        g.MapPut("/{id:guid}", async (Guid id, ActualizarModuloRequest body, HttpContext ctx, IAmACommandProcessor cp, CancellationToken ct) =>
        {
            if (ctx.User.ObtenerUsuarioId() is not { } actor)
            {
                return Respuestas.Problema(StatusCodes.Status401Unauthorized, "No autenticado");
            }

            var cmd = new ActualizarModuloCommand(actor, ctx.User.ObtenerEmail() ?? string.Empty,
                Alcance.SoloPropio(ctx.User.ObtenerRoles()), ctx.ObtenerContexto(), id, body);
            await cp.SendAsync(cmd, cancellationToken: ct);
            return cmd.Resultado!.EsOk ? Results.Ok(cmd.Resultado.Valor) : Respuestas.AProblema(cmd.Resultado);
        }).RequireAuthorization(Permisos.ModulesWrite);

        g.MapPost("/{id:guid}/archivar", async (Guid id, ArchivarModuloRequest body, HttpContext ctx, IAmACommandProcessor cp, CancellationToken ct) =>
        {
            if (ctx.User.ObtenerUsuarioId() is not { } actor)
            {
                return Respuestas.Problema(StatusCodes.Status401Unauthorized, "No autenticado");
            }

            var cmd = new ArchivarModuloCommand(actor, ctx.User.ObtenerEmail() ?? string.Empty,
                Alcance.SoloPropio(ctx.User.ObtenerRoles()), ctx.ObtenerContexto(), id, body);
            await cp.SendAsync(cmd, cancellationToken: ct);
            return cmd.Resultado!.EsOk ? Results.Ok(cmd.Resultado.Valor) : Respuestas.AProblema(cmd.Resultado);
        }).RequireAuthorization(Permisos.ModulesWrite);
    }
}
