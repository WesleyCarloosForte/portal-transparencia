using Paramore.Brighter;
using TransparenciaPuertoAdela.Api.Infraestructura;
using TransparenciaPuertoAdela.Contracts.Admin;
using TransparenciaPuertoAdela.Contracts.Seguridad;
using TransparenciaPuertoAdela.Domain.Comandos;
using TransparenciaPuertoAdela.Security.Usuarios;

namespace TransparenciaPuertoAdela.Api.Endpoints;

public static class AdminUsuariosEndpoints
{
    public static void MapAdminUsuarios(this RouteGroupBuilder api)
    {
        var grupo = api.MapGroup("/admin/usuarios").RequireAuthorization(Permisos.UsersManage);

        grupo.MapGet("", async (ConsultaUsuarios consulta, CancellationToken ct, int pagina = 1, int tamano = 20) =>
        {
            if (Paginacion.Validar(pagina, tamano) is { } error)
            {
                return error;
            }

            return Results.Ok(await consulta.ListarAsync(pagina, tamano, ct));
        });

        grupo.MapPost("", async (CrearUsuarioRequest body, HttpContext ctx, IAmACommandProcessor cp, CancellationToken ct) =>
        {
            var actor = ctx.User.ObtenerUsuarioId();
            if (actor is null)
            {
                return Respuestas.Problema(StatusCodes.Status401Unauthorized, "No autenticado");
            }

            var cmd = new CrearUsuarioCommand(actor.Value, ctx.User.ObtenerEmail() ?? string.Empty,
                ctx.User.ObtenerRoles(), body, ctx.ObtenerContexto());
            await cp.SendAsync(cmd, cancellationToken: ct);
            return cmd.Resultado!.EsOk
                ? Results.Json(cmd.Resultado.Valor, statusCode: StatusCodes.Status201Created)
                : Respuestas.AProblema(cmd.Resultado);
        });
    }
}
