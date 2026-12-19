using Microsoft.Extensions.Options;
using TransparenciaPuertoAdela.Api.Infraestructura;
using TransparenciaPuertoAdela.Domain.Archivos;
using TransparenciaPuertoAdela.Domain.Archivos.Csv;
using TransparenciaPuertoAdela.Domain.Casos;
using TransparenciaPuertoAdela.Domain.Contenidos;
using TransparenciaPuertoAdela.Domain.Modulos;
using TransparenciaPuertoAdela.Domain.Publicaciones;

namespace TransparenciaPuertoAdela.Api.Endpoints;

/// <summary>API publica anonima: solo lee el snapshot de la version publicada. Con limite de peticiones por IP.</summary>
public static class PublicoEndpoints
{
    public const string PoliticaLimite = "publico";
    public const string PoliticaLimiteCsv = "publico-csv";

    public static void MapPublico(this RouteGroupBuilder api)
    {
        var g = api.MapGroup("/publico").AllowAnonymous().RequireRateLimiting(PoliticaLimite);

        g.MapGet("/modulos", async (IModuloRepositorio repo, IPublicacionRepositorio pubs, CancellationToken ct) =>
            Results.Ok(ModuloMapeo.ADtosPublicos(
                await repo.ListarPublicosAsync(ct), await repo.ObtenerMapaPadresAsync(ct), await pubs.TotalesPublicosPorModuloAsync(ct))));

        g.MapGet("/modulos/{slug}", async (string slug, IModuloRepositorio repo, IPublicacionRepositorio pubs, CancellationToken ct) =>
        {
            if (await repo.ObtenerPublicoPorSlugAsync(slug, ct) is not { } m)
            {
                return Respuestas.Problema(StatusCodes.Status404NotFound, "No encontrado");
            }

            var dto = ModuloMapeo.ADtosPublicos(await repo.ListarPublicosAsync(ct), await repo.ObtenerMapaPadresAsync(ct), await pubs.TotalesPublicosPorModuloAsync(ct))
                .FirstOrDefault(d => d.Id == m.Id);
            if (dto is null)
            {
                return Respuestas.Problema(StatusCodes.Status404NotFound, "No encontrado");
            }

            var letras = await repo.ListarLetrasPublicasPorModuloAsync(m.Id, ct);
            return Results.Ok(dto with { Letras = letras });
        });

        g.MapGet("/contenidos", async (IContenidoRepositorio repo, CancellationToken ct, string? grupo = null) =>
        {
            if (grupo is not null && !GruposContenido.EsValido(grupo))
            {
                return Respuestas.Problema(StatusCodes.Status400BadRequest, "Grupo invalido");
            }

            return Results.Ok((await repo.ListarPublicosAsync(grupo, ct)).Select(ContenidoMapeo.ADtoPublico).ToList());
        });

        g.MapGet("/redes-sociales", async (IContenidoRepositorio repo, CancellationToken ct) =>
        {
            var items = await repo.ListarAsync(GruposContenido.Redes, ct);
            return Results.Ok(RedesSocialesMapeo.ADto(items));
        });

        g.MapGet("/publicaciones", async (IPublicacionRepositorio repo, CancellationToken ct,
            int pagina = 1, int tamano = 20, string? moduloSlug = null, string? tipoDocumento = null,
            int? anioPeriodo = null, int? numeroPeriodo = null, string? dependencia = null, string? q = null,
            int? mes = null, string? orden = null, string? excluirModuloSlug = null, string? letra = null) =>
        {
            if (Paginacion.Validar(pagina, tamano) is { } error)
            {
                return error;
            }

            if (ValidarFiltros(q, moduloSlug, tipoDocumento, dependencia, mes, orden, excluirModuloSlug) is { } invalido)
            {
                return invalido;
            }

            return Results.Ok(await repo.BuscarPublicasAsync(new FiltroPublicacionesPublicas(
                pagina, tamano, moduloSlug, tipoDocumento, anioPeriodo, numeroPeriodo, dependencia, q, mes, orden, excluirModuloSlug, letra), ct));
        });

        // Ruta literal: tiene prioridad sobre /publicaciones/{idOSlugId}.
        g.MapGet("/publicaciones/filtros", async (IPublicacionRepositorio repo, CancellationToken ct,
            string? moduloSlug = null, string? tipoDocumento = null, int? anioPeriodo = null, string? dependencia = null,
            string? q = null, int? mes = null, string? excluirModuloSlug = null) =>
        {
            if (ValidarFiltros(q, moduloSlug, tipoDocumento, dependencia, mes, null, excluirModuloSlug) is { } invalido)
            {
                return invalido;
            }

            return Results.Ok(await repo.ObtenerFiltrosPublicosAsync(new FiltroPublicacionesPublicas(
                ModuloSlug: moduloSlug, TipoDocumento: tipoDocumento, AnioPeriodo: anioPeriodo, Dependencia: dependencia,
                Q: q, Mes: mes, ExcluirModuloSlug: excluirModuloSlug), ct));
        });

        g.MapGet("/publicaciones/{idOSlugId}", async (string idOSlugId, IPublicacionRepositorio repo, CancellationToken ct) =>
            await repo.ObtenerPublicaAsync(idOSlugId, ct) is { } d
                ? Results.Ok(d)
                : Respuestas.Problema(StatusCodes.Status404NotFound, "No encontrado"));

        // Mismo enlace de siempre: sin parametros descarga (attachment). ?disposicion=inline lo muestra en linea
        // solo para los tipos de la lista cerrada (PoliticaVisualizacion); los demas siempre se descargan.
        g.MapGet("/publicaciones/{id:guid}/archivos/{archivoId:guid}/descargar", async (Guid id, Guid archivoId,
            HttpContext ctx, IPublicacionRepositorio repo, IAlmacenArchivos almacen, CancellationToken ct,
            string? disposicion = null) =>
        {
            if (disposicion is not (null or "attachment" or "inline"))
            {
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["disposicion"] = ["Debe ser attachment o inline."] });
            }

            return await repo.ObtenerArchivoPublicoAsync(id, archivoId, ct) is { } d
                ? DescargasHttp.Publico(ctx, almacen, d, disposicion == "inline")
                : Respuestas.Problema(StatusCodes.Status404NotFound, "No encontrado");
        });

        // Vista publica de un CSV publicado, paginada en servidor y leida en streaming. Tope de tamano, politica de limite
        // propia (RateLimit:Csv) y concurrencia global acotada (VistaCsv:ConcurrenciaMaxima).
        g.MapGet("/publicaciones/{id:guid}/archivos/{archivoId:guid}/csv", async (Guid id, Guid archivoId,
            HttpContext ctx, IPublicacionRepositorio repo, IAlmacenArchivos almacen, CacheVistaCsv cache,
            LimitadorVistaCsv limitador, IOptions<OpcionesVistaCsv> opciones, CancellationToken ct,
            int pagina = 1, int tamano = LectorCsvPaginado.TamanoPaginaPorDefecto) =>
        {
            var o = opciones.Value;
            var errores = new Dictionary<string, string[]>();
            if (pagina < 1)
            {
                errores["pagina"] = ["Debe ser >= 1."];
            }

            if (tamano is < 1 or > LectorCsvPaginado.TamanoPaginaMaximo)
            {
                errores["tamano"] = [$"Debe estar entre 1 y {LectorCsvPaginado.TamanoPaginaMaximo}."];
            }

            if (errores.Count > 0)
            {
                return Results.ValidationProblem(errores);
            }

            if (await repo.ObtenerArchivoPublicoAsync(id, archivoId, ct) is not { } d)
            {
                return Respuestas.Problema(StatusCodes.Status404NotFound, "No encontrado");
            }

            if (d.TipoValidado != TiposArchivo.Csv || d.Codificacion is null)
            {
                return Respuestas.Problema(StatusCodes.Status400BadRequest, "La vista tabular solo existe para CSV");
            }

            // Tope de tamano con el tamano guardado, antes de abrir el archivo. La descarga no se limita.
            if (d.TamanoBytes > o.TamanoMaximoBytes)
            {
                return Respuestas.Problema(StatusCodes.Status413PayloadTooLarge, "Archivo demasiado grande para la vista tabular",
                    $"El archivo supera los {o.TamanoMaximoBytes / (1024 * 1024)} MB admitidos para verlo como tabla. Descárguelo para abrirlo en su equipo.",
                    "csv_demasiado_grande");
            }

            using var cupo = limitador.Intentar();
            if (cupo is null)
            {
                ctx.Response.Headers.RetryAfter = o.ReintentarDespuesSegundos.ToString();
                return Respuestas.Problema(StatusCodes.Status503ServiceUnavailable, "Servicio ocupado",
                    "Hay muchas vistas de tabla en curso. Intente de nuevo en unos segundos o descargue el archivo.", "csv_ocupado");
            }

            // La autorizacion ya se resolvio arriba; la cache solo evita recontar y redetectar el separador.
            var conocidos = cache.Obtener(d.Sha256, d.Codificacion);
            var limites = new LimitesVistaCsv(o.MaxCaracteresCelda, o.MaxColumnas);
            try
            {
                var dto = await Task.Run(() => LectorCsvPaginado.Leer(
                    () => almacen.Abrir(d.StorageKey), archivoId, d.Codificacion, pagina, tamano, limites, conocidos, ct), ct);
                if (conocidos is null)
                {
                    cache.Guardar(d.Sha256, d.Codificacion, new MetadatosCsv(dto.Separador[0], dto.TotalFilas));
                }

                return Results.Ok(dto);
            }
            catch (LimiteCsvExcedidoException)
            {
                return Respuestas.Problema(StatusCodes.Status422UnprocessableEntity, "Demasiadas columnas para la vista tabular",
                    $"El archivo tiene más de {o.MaxColumnas} columnas y no se puede mostrar como tabla. Descárguelo para abrirlo en su equipo.",
                    "csv_demasiadas_columnas");
            }
            catch (FileNotFoundException)
            {
                return Respuestas.Problema(StatusCodes.Status404NotFound, "No encontrado");
            }
            catch (FormatException)
            {
                return Respuestas.Problema(StatusCodes.Status422UnprocessableEntity, "El CSV no se pudo leer");
            }
        }).RequireRateLimiting(PoliticaLimiteCsv);
    }

    private static IResult? ValidarFiltros(string? q, string? moduloSlug, string? tipoDocumento, string? dependencia, int? mes, string? orden, string? excluirModuloSlug = null)
    {
        if (q is { Length: > 200 } || moduloSlug is { Length: > 100 } || tipoDocumento is { Length: > 100 } || dependencia is { Length: > 200 } || excluirModuloSlug is { Length: > 100 })
        {
            return Respuestas.Problema(StatusCodes.Status400BadRequest, "Parametro demasiado largo");
        }

        var errores = new Dictionary<string, string[]>();
        if (mes is < 1 or > 12)
        {
            errores["mes"] = ["Debe estar entre 1 y 12."];
        }

        if (!OrdenPublicaciones.EsValido(orden))
        {
            errores["orden"] = [$"Valores admitidos: {OrdenPublicaciones.Periodo}, {OrdenPublicaciones.Fecha}."];
        }

        return errores.Count == 0 ? null : Results.ValidationProblem(errores);
    }
}
