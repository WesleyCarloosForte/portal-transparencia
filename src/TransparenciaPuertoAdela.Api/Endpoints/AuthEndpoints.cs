using Microsoft.AspNetCore.Antiforgery;
using Paramore.Brighter;
using TransparenciaPuertoAdela.Api.Infraestructura;
using TransparenciaPuertoAdela.Contracts.Auth;
using TransparenciaPuertoAdela.Domain.Comandos;
using TransparenciaPuertoAdela.Domain.Resultados;
using TransparenciaPuertoAdela.Security.Usuarios;

namespace TransparenciaPuertoAdela.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuth(this RouteGroupBuilder api)
    {
        var auth = api.MapGroup("/auth");

        auth.MapGet("/csrf", (HttpContext ctx, IAntiforgery antiforgery) =>
        {
            CsrfCookie.Emitir(ctx, antiforgery, ctx.User.ObtenerUsuarioId());
            return Results.NoContent();
        }).AllowAnonymous();

        auth.MapPost("/login", async (LoginRequest body, HttpContext ctx, IAmACommandProcessor cp,
            IAntiforgery antiforgery, CancellationToken ct) =>
        {
            var cmd = new IniciarSesionCommand(body.Email, body.Password, body.CodigoMfa, ctx.ObtenerContexto());
            await cp.SendAsync(cmd, cancellationToken: ct);
            var r = cmd.Resultado!;
            if (!r.EsOk)
            {
                return Respuestas.AProblema(r);
            }

            if (r.Valor!.Usuario is { } usuario)
            {
                // El token CSRF queda atado a la identidad: se reemite con el usuario recien autenticado.
                CsrfCookie.Emitir(ctx, antiforgery, usuario.Id);
            }

            return Results.Ok(r.Valor);
        }).AllowAnonymous().RequireRateLimiting("login");

        auth.MapPost("/logout", async (HttpContext ctx, IAmACommandProcessor cp, IAntiforgery antiforgery, CancellationToken ct) =>
        {
            var cmd = new CerrarSesionCommand(ctx.User.ObtenerUsuarioId(), ctx.User.ObtenerEmail(), ctx.ObtenerContexto());
            await cp.SendAsync(cmd, cancellationToken: ct);
            CsrfCookie.Emitir(ctx, antiforgery, null);
            return Results.NoContent();
        }).RequireAuthorization();

        auth.MapGet("/me", async (HttpContext ctx, ConsultaUsuarios consulta, CancellationToken ct) =>
        {
            var id = ctx.User.ObtenerUsuarioId();
            var me = id is null ? null : await consulta.ObtenerMeAsync(id.Value, ctx.User.MfaPendiente(), ct);
            return me is null
                ? Respuestas.Problema(StatusCodes.Status401Unauthorized, "No autenticado")
                : Results.Ok(me);
        }).RequireAuthorization();

        auth.MapPost("/mfa/configurar", async (HttpContext ctx, IAmACommandProcessor cp, CancellationToken ct) =>
        {
            var id = ctx.User.ObtenerUsuarioId();
            if (id is null)
            {
                return Respuestas.Problema(StatusCodes.Status401Unauthorized, "No autenticado");
            }

            var cmd = new ConfigurarMfaCommand(id.Value, ctx.ObtenerContexto());
            await cp.SendAsync(cmd, cancellationToken: ct);
            return cmd.Resultado!.EsOk ? Results.Ok(cmd.Resultado.Valor) : Respuestas.AProblema(cmd.Resultado);
        }).RequireAuthorization();

        auth.MapPost("/mfa/activar", async (MfaActivarRequest body, HttpContext ctx, IAmACommandProcessor cp, CancellationToken ct) =>
        {
            var id = ctx.User.ObtenerUsuarioId();
            if (id is null)
            {
                return Respuestas.Problema(StatusCodes.Status401Unauthorized, "No autenticado");
            }

            var cmd = new ActivarMfaCommand(id.Value, body.Codigo, ctx.ObtenerContexto());
            await cp.SendAsync(cmd, cancellationToken: ct);
            return cmd.Resultado!.EsOk ? Results.NoContent() : Respuestas.AProblema(cmd.Resultado);
        }).RequireAuthorization();
    }
}
