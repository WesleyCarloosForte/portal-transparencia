using TransparenciaPuertoAdela.Api.Infraestructura;
using TransparenciaPuertoAdela.Domain.Archivos;
using TransparenciaPuertoAdela.Domain.Casos;
using TransparenciaPuertoAdela.Domain.Modulos;
using TransparenciaPuertoAdela.Domain.Publicaciones;

namespace TransparenciaPuertoAdela.Api.Endpoints;

/// <summary>API publica anonima: solo lee el snapshot de la version publicada. Con limite de peticiones por IP.</summary>
public static class PublicoEndpoints
{
    public const string PoliticaLimite = "publico";

    public static void MapPublico(this RouteGroupBuilder api)
    {
        var g = api.MapGroup("/publico").AllowAnonymous().RequireRateLimiting(PoliticaLimite);

        g.MapGet("/modulos", async (IModuloRepositorio repo, CancellationToken ct) =>
            Results.Ok((await repo.ListarPublicosAsync(ct)).Select(ModuloMapeo.ADtoPublico).ToList()));

        g.MapGet("/modulos/{slug}", async (string slug, IModuloRepositorio repo, CancellationToken ct) =>
            await repo.ObtenerPublicoPorSlugAsync(slug, ct) is { } m
                ? Results.Ok(ModuloMapeo.ADtoPublico(m))
                : Respuestas.Problema(StatusCodes.Status404NotFound, "No encontrado"));

        g.MapGet("/publicaciones", async (IPublicacionRepositorio repo, CancellationToken ct,
            int pagina = 1, int tamano = 20, string? moduloSlug = null, string? tipoDocumento = null,
            int? anioPeriodo = null, int? numeroPeriodo = null, string? dependencia = null, string? q = null) =>
        {
            if (Paginacion.Validar(pagina, tamano) is { } error)
            {
                return error;
            }

            if (q is { Length: > 200 } || moduloSlug is { Length: > 100 } || tipoDocumento is { Length: > 100 } || dependencia is { Length: > 200 })
            {
                return Respuestas.Problema(StatusCodes.Status400BadRequest, "Parametro demasiado largo");
            }

            return Results.Ok(await repo.BuscarPublicasAsync(new FiltroPublicacionesPublicas(
                pagina, tamano, moduloSlug, tipoDocumento, anioPeriodo, numeroPeriodo, dependencia, q), ct));
        });

        g.MapGet("/publicaciones/{idOSlugId}", async (string idOSlugId, IPublicacionRepositorio repo, CancellationToken ct) =>
            await repo.ObtenerPublicaAsync(idOSlugId, ct) is { } d
                ? Results.Ok(d)
                : Respuestas.Problema(StatusCodes.Status404NotFound, "No encontrado"));

        g.MapGet("/publicaciones/{id:guid}/archivos/{archivoId:guid}/descargar", async (Guid id, Guid archivoId,
            IPublicacionRepositorio repo, IAlmacenArchivos almacen, CancellationToken ct) =>
            await repo.ObtenerArchivoPublicoAsync(id, archivoId, ct) is { } d
                ? DescargasHttp.Archivo(almacen, d.StorageKey, d.NombreEnPublicacion, d.MimeType)
                : Respuestas.Problema(StatusCodes.Status404NotFound, "No encontrado"));
    }
}
