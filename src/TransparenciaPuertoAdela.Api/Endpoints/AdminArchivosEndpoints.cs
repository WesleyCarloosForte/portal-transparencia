using Microsoft.AspNetCore.Http.Features;
using Paramore.Brighter;
using TransparenciaPuertoAdela.Api.Infraestructura;
using TransparenciaPuertoAdela.Contracts.Seguridad;
using TransparenciaPuertoAdela.Domain.Archivos;
using TransparenciaPuertoAdela.Domain.Archivos.Csv;
using TransparenciaPuertoAdela.Domain.Comandos;
using TransparenciaPuertoAdela.Domain.Comunes;
using TransparenciaPuertoAdela.Domain.Publicaciones;

namespace TransparenciaPuertoAdela.Api.Endpoints;

public static class AdminArchivosEndpoints
{
    /// <summary>Sobrante del multipart (limites y campos) sobre el tope del archivo; nginx usa tope + este margen.</summary>
    public const long SobranteMultipartBytes = 1024 * 1024;

    public static void MapAdminArchivos(this RouteGroupBuilder api)
    {
        var g = api.MapGroup("/admin/archivos");

        // El antiforgery automatico de minimal APIs se desactiva SOLO aqui: CsrfEndpointFilter (grupo /api) sigue
        // exigiendo X-XSRF-TOKEN antes de leer el cuerpo.
        g.MapPost("", async (HttpContext ctx, IAmACommandProcessor cp, IAlmacenArchivos almacen, CancellationToken ct) =>
        {
            if (ctx.User.ObtenerUsuarioId() is not { } actor)
            {
                return Respuestas.Problema(StatusCodes.Status401Unauthorized, "No autenticado");
            }

            var maximo = almacen.TamanoMaximoBytes + SobranteMultipartBytes;
            if (ctx.Request.ContentLength > maximo)
            {
                return Respuestas.Problema(StatusCodes.Status413PayloadTooLarge, "Archivo demasiado grande");
            }

            var limite = ctx.Features.Get<IHttpMaxRequestBodySizeFeature>();
            if (limite is { IsReadOnly: false })
            {
                limite.MaxRequestBodySize = maximo;
            }

            if (!ctx.Request.HasFormContentType)
            {
                return Respuestas.Problema(StatusCodes.Status400BadRequest, "Se esperaba multipart/form-data con el campo 'archivo'");
            }

            IFormCollection form;
            try
            {
                form = await ctx.Request.ReadFormAsync(ct);
            }
            catch (Exception ex) when (ex is InvalidDataException or BadHttpRequestException { StatusCode: StatusCodes.Status413PayloadTooLarge })
            {
                return Respuestas.Problema(StatusCodes.Status413PayloadTooLarge, "Archivo demasiado grande");
            }

            var archivo = form.Files.GetFile("archivo");
            if (archivo is null)
            {
                return Respuestas.Problema(StatusCodes.Status400BadRequest, "Falta el campo 'archivo'");
            }

            await using var contenido = archivo.OpenReadStream();
            var cmd = new SubirArchivoCommand(actor, ctx.User.ObtenerEmail() ?? string.Empty,
                Alcance.SoloPropio(ctx.User.ObtenerRoles()), ctx.ObtenerContexto(), contenido, archivo.FileName,
                form["codificacion"].FirstOrDefault(),
                string.Equals(form["confirmarCodificacion"].FirstOrDefault(), "true", StringComparison.OrdinalIgnoreCase),
                form["separador"].FirstOrDefault());
            await cp.SendAsync(cmd, cancellationToken: ct);
            return cmd.Resultado!.EsOk
                ? Results.Json(cmd.Resultado.Valor, statusCode: StatusCodes.Status201Created)
                : Respuestas.AProblema(cmd.Resultado);
        }).RequireAuthorization(Permisos.PublicationsWrite).DisableAntiforgery();

        g.MapGet("/{id:guid}/vista-previa", async (Guid id, HttpContext ctx, IArchivoRepositorio archivos,
            IPublicacionRepositorio publicaciones, IAlmacenArchivos almacen, CancellationToken ct) =>
        {
            if (ctx.User.ObtenerUsuarioId() is not { } actor)
            {
                return Respuestas.Problema(StatusCodes.Status401Unauthorized, "No autenticado");
            }

            var a = await archivos.ObtenerAsync(id, ct);
            var visible = a is not null && (!Alcance.SoloPropio(ctx.User.ObtenerRoles())
                                            || a.CreadoPor == actor
                                            || await publicaciones.ArchivoPerteneceAFichasDeAsync(id, actor, ct));
            if (!visible)
            {
                return Respuestas.Problema(StatusCodes.Status404NotFound, "No encontrado");
            }

            if (a!.TipoValidado != TiposArchivo.Csv || a.Codificacion is null)
            {
                return Respuestas.Problema(StatusCodes.Status400BadRequest, "La vista previa solo existe para CSV");
            }

            await using var flujo = almacen.Abrir(a.StorageKey);
            if (flujo is null)
            {
                return Respuestas.Problema(StatusCodes.Status404NotFound, "No encontrado");
            }

            using var ms = new MemoryStream();
            await flujo.CopyToAsync(ms, ct);
            return Results.Ok(GeneradorVistaPreviaCsv.Generar(a.Id, ms.ToArray(), a.Codificacion));
        }).RequireAuthorization(Permisos.PublicationsRead);
    }
}
