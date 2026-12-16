using Paramore.Brighter;
using TransparenciaPuertoAdela.Api.Infraestructura;
using TransparenciaPuertoAdela.Contracts.Publicaciones;
using TransparenciaPuertoAdela.Contracts.Seguridad;
using TransparenciaPuertoAdela.Domain.Archivos;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Domain.Comandos;
using TransparenciaPuertoAdela.Domain.Comunes;
using TransparenciaPuertoAdela.Domain.Publicaciones;

namespace TransparenciaPuertoAdela.Api.Endpoints;

public static class AdminPublicacionesEndpoints
{
    public static void MapAdminPublicaciones(this RouteGroupBuilder api)
    {
        var g = api.MapGroup("/admin/publicaciones");

        g.MapGet("", async (HttpContext ctx, IPublicacionRepositorio repo, CancellationToken ct,
            int pagina = 1, int tamano = 20, string? estado = null, Guid? moduloId = null, int? anioPeriodo = null, string? q = null) =>
        {
            if (Paginacion.Validar(pagina, tamano) is { } error)
            {
                return error;
            }

            if (q is { Length: > 200 })
            {
                return Respuestas.Problema(StatusCodes.Status400BadRequest, "Busqueda demasiado larga");
            }

            var propio = Alcance.SoloPropio(ctx.User.ObtenerRoles()) ? ctx.User.ObtenerUsuarioId() : null;
            return Results.Ok(await repo.ListarAdminAsync(
                new FiltroPublicacionesAdmin(pagina, tamano, estado, moduloId, anioPeriodo, q, propio), ct));
        }).RequireAuthorization(Permisos.PublicationsRead);

        g.MapGet("/{id:guid}", async (Guid id, HttpContext ctx, IPublicacionRepositorio repo, CancellationToken ct) =>
        {
            var d = await repo.ObtenerDetalleAdminAsync(id, ct);
            return d is null || !Visible(ctx, d.CreadoPor)
                ? Respuestas.Problema(StatusCodes.Status404NotFound, "No encontrado")
                : Results.Ok(d);
        }).RequireAuthorization(Permisos.PublicationsRead);

        g.MapPost("", async (GuardarPublicacionRequest body, HttpContext ctx, IAmACommandProcessor cp, CancellationToken ct) =>
        {
            if (ctx.User.ObtenerUsuarioId() is not { } actor)
            {
                return Respuestas.Problema(StatusCodes.Status401Unauthorized, "No autenticado");
            }

            var cmd = new CrearPublicacionCommand(actor, ctx.User.ObtenerEmail() ?? string.Empty,
                Alcance.SoloPropio(ctx.User.ObtenerRoles()), ctx.ObtenerContexto(), body);
            await cp.SendAsync(cmd, cancellationToken: ct);
            return cmd.Resultado!.EsOk
                ? Results.Json(cmd.Resultado.Valor, statusCode: StatusCodes.Status201Created)
                : Respuestas.AProblema(cmd.Resultado);
        }).RequireAuthorization(Permisos.PublicationsWrite);

        g.MapPut("/{id:guid}", async (Guid id, GuardarPublicacionRequest body, HttpContext ctx, IAmACommandProcessor cp, CancellationToken ct) =>
        {
            if (ctx.User.ObtenerUsuarioId() is not { } actor)
            {
                return Respuestas.Problema(StatusCodes.Status401Unauthorized, "No autenticado");
            }

            var cmd = new EditarPublicacionCommand(actor, ctx.User.ObtenerEmail() ?? string.Empty,
                Alcance.SoloPropio(ctx.User.ObtenerRoles()), ctx.ObtenerContexto(), id, body);
            await cp.SendAsync(cmd, cancellationToken: ct);
            return cmd.Resultado!.EsOk ? Results.Ok(cmd.Resultado.Valor) : Respuestas.AProblema(cmd.Resultado);
        }).RequireAuthorization(Permisos.PublicationsWrite);

        Transicion(g, "/{id:guid}/nueva-version", AccionPublicacion.NuevaVersion, Permisos.PublicationsWrite);
        Transicion(g, "/{id:guid}/enviar-revision", AccionPublicacion.EnviarRevision, Permisos.PublicationsWrite);
        Transicion(g, "/{id:guid}/aprobar", AccionPublicacion.Aprobar, Permisos.PublicationsApprove);
        Transicion(g, "/{id:guid}/rechazar", AccionPublicacion.Rechazar, Permisos.PublicationsApprove);
        Transicion(g, "/{id:guid}/publicar", AccionPublicacion.Publicar, Permisos.PublicationsPublish);
        Transicion(g, "/{id:guid}/archivar", AccionPublicacion.Archivar, Permisos.PublicationsRetire);

        g.MapGet("/{id:guid}/archivos/{archivoId:guid}/descargar", async (Guid id, Guid archivoId, HttpContext ctx,
            IPublicacionRepositorio publicaciones, IArchivoRepositorio archivos, IAlmacenArchivos almacen,
            IAuditoriaRepositorio auditoria, CancellationToken ct) =>
        {
            var d = await publicaciones.ObtenerDetalleAdminAsync(id, ct);
            if (d is null || !Visible(ctx, d.CreadoPor) || !await publicaciones.ArchivoPerteneceAFichaAsync(id, archivoId, ct))
            {
                return Respuestas.Problema(StatusCodes.Status404NotFound, "No encontrado");
            }

            var a = await archivos.ObtenerAsync(archivoId, ct);
            if (a is null || almacen.Abrir(a.StorageKey) is not { } probe)
            {
                return Respuestas.Problema(StatusCodes.Status404NotFound, "No encontrado");
            }

            await probe.DisposeAsync();
            var ctxSol = ctx.ObtenerContexto();
            await auditoria.RegistrarAsync(new AuditoriaEvento
            {
                ActorId = ctx.User.ObtenerUsuarioId(),
                ActorEmail = ctx.User.ObtenerEmail(),
                Accion = AccionesAuditoria.ArchivoDescargaAdmin,
                Resultado = ResultadoAuditoria.Ok,
                Entidad = "archivos",
                EntidadId = archivoId.ToString(),
                Ip = ctxSol.Ip,
                UserAgent = ctxSol.UserAgent,
                Detalle = $"publicacion={id}", // sin contenido ni nombres de columnas
            }, ct);
            return DescargasHttp.Archivo(almacen, a.StorageKey, a.NombreOriginal, a.MimeType);
        }).RequireAuthorization(Permisos.PublicationsRead);
    }

    private static bool Visible(HttpContext ctx, Guid creadoPor) =>
        !Alcance.SoloPropio(ctx.User.ObtenerRoles()) || ctx.User.ObtenerUsuarioId() == creadoPor;

    private static void Transicion(RouteGroupBuilder g, string ruta, AccionPublicacion accion, string permiso) =>
        g.MapPost(ruta, async (Guid id, TransicionRequest body, HttpContext ctx, IAmACommandProcessor cp, CancellationToken ct) =>
        {
            if (ctx.User.ObtenerUsuarioId() is not { } actor)
            {
                return Respuestas.Problema(StatusCodes.Status401Unauthorized, "No autenticado");
            }

            var cmd = new TransicionPublicacionCommand(actor, ctx.User.ObtenerEmail() ?? string.Empty,
                Alcance.SoloPropio(ctx.User.ObtenerRoles()), ctx.ObtenerContexto(), id, accion, body.VersionEsperada, body.Motivo);
            await cp.SendAsync(cmd, cancellationToken: ct);
            return cmd.Resultado!.EsOk ? Results.Ok(cmd.Resultado.Valor) : Respuestas.AProblema(cmd.Resultado);
        }).RequireAuthorization(permiso);
}
