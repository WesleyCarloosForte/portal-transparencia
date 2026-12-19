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

        api.MapGet("/admin/redes-sociales", async (IContenidoRepositorio repo, CancellationToken ct) =>
        {
            var items = await repo.ListarAsync(GruposContenido.Redes, ct);
            return Results.Ok(RedesSocialesMapeo.ADto(items));
        }).RequireAuthorization(Permisos.ContenidosRead);

        api.MapPut("/admin/redes-sociales", async (
            ActualizarRedesSocialesRequest body, HttpContext ctx, IContenidoRepositorio repo, TimeProvider reloj, CancellationToken ct) =>
        {
            if (ctx.User.ObtenerUsuarioId() is not { } actor)
            {
                return Respuestas.Problema(StatusCodes.Status401Unauthorized, "No autenticado");
            }

            var errores = ValidadorRedesSociales.Validar(body.FacebookUrl, body.InstagramUrl, body.InstagramPostsUrls);
            if (errores.Count > 0)
            {
                return Results.ValidationProblem(errores);
            }

            var ahora = reloj.GetUtcNow();
            var existentes = await repo.ListarAsync(GruposContenido.Redes, ct);
            var actualVersion = existentes.Count == 0 ? 0 : existentes.Max(x => x.TokenConcurrencia);
            if (body.VersionEsperada != actualVersion && existentes.Count > 0)
            {
                return Respuestas.Problema(StatusCodes.Status409Conflict, "La configuracion de redes sociales fue modificada por otro usuario.");
            }

            var postsJson = System.Text.Json.JsonSerializer.Serialize(
                (body.InstagramPostsUrls ?? []).Select(x => x.Trim()).Where(x => x.Length > 0).ToList());

            await GuardarClaveAsync(repo, existentes, ValidadorRedesSociales.ClaveFacebook, "Facebook oficial", "Enlace a la pagina oficial de Facebook.", body.FacebookUrl?.Trim(), 1, true, actor, ahora, ct);
            await GuardarClaveAsync(repo, existentes, ValidadorRedesSociales.ClaveInstagram, "Instagram oficial", "Enlace al perfil oficial de Instagram.", body.InstagramUrl?.Trim(), 2, true, actor, ahora, ct);
            await GuardarClaveAsync(repo, existentes, ValidadorRedesSociales.ClaveInstagramPosts, "Publicaciones de Instagram", postsJson, null, 3, true, actor, ahora, ct);
            await GuardarClaveAsync(repo, existentes, ValidadorRedesSociales.ClaveVisibleInicio, "Mostrar redes en Inicio", "Controla si el bloque de redes sociales se muestra en la portada.", null, 4, body.VisibleEnInicio, actor, ahora, ct);

            var actualizados = await repo.ListarAsync(GruposContenido.Redes, ct);
            return Results.Ok(RedesSocialesMapeo.ADto(actualizados));
        }).RequireAuthorization(Permisos.ContenidosWrite);
    }

    private static async Task GuardarClaveAsync(
        IContenidoRepositorio repo,
        IReadOnlyList<ContenidoInstitucional> existentes,
        string clave,
        string titulo,
        string texto,
        string? enlace,
        int orden,
        bool visible,
        Guid actor,
        DateTimeOffset ahora,
        CancellationToken ct)
    {
        var textoFinal = string.IsNullOrWhiteSpace(texto) ? " " : texto;
        var existente = existentes.FirstOrDefault(x => x.Clave == clave);
        if (existente is null)
        {
            var res = ContenidoInstitucional.Crear(clave, GruposContenido.Redes, null, titulo, textoFinal, enlace, false, orden, visible, actor, ahora);
            if (res.EsOk)
            {
                await repo.AgregarAsync(res.Valor!, null, ct);
            }
        }
        else
        {
            // ListarAsync no rastrea (AsNoTracking): hay que recargar la entidad para que SaveChanges la escriba.
            var seguido = (await repo.ObtenerAsync(existente.Id, ct))!;
            seguido.Actualizar(null, titulo, textoFinal, enlace, false, orden, visible, seguido.TokenConcurrencia, actor, ahora);
            await repo.GuardarAsync(seguido, null, ct);
        }
    }
}
