using Microsoft.Net.Http.Headers;
using TransparenciaPuertoAdela.Domain.Archivos;
using TransparenciaPuertoAdela.Domain.Publicaciones;

namespace TransparenciaPuertoAdela.Api.Infraestructura;

/// <summary>Descargas seguras: siempre attachment, nombre saneado, tipo fijado por el servidor y nosniff.</summary>
public static class DescargasHttp
{
    public static IResult Archivo(IAlmacenArchivos almacen, string storageKey, string nombre, string mime)
    {
        var flujo = almacen.Abrir(storageKey);
        return flujo is null
            ? Respuestas.Problema(StatusCodes.Status404NotFound, "No encontrado")
            : Results.File(flujo, mime, SanearNombre(nombre), enableRangeProcessing: false);
    }

    /// <summary>CSP del SVG servido en linea: no ejecuta nada ni siquiera si se abre directamente.</summary>
    public const string CspSvg = "default-src 'none'; style-src 'unsafe-inline'; sandbox; frame-ancestors 'none'";

    /// <summary>
    /// Archivo publico para el visitante: attachment (por defecto) o inline solo si el tipo esta en la lista cerrada.
    /// Content-Type fijado por el servidor, nosniff y Range (206). El original no se modifica.
    /// </summary>
    public static IResult Publico(HttpContext ctx, IAlmacenArchivos almacen, ArchivoPublicoDescarga d, bool enLinea)
    {
        var flujo = almacen.Abrir(d.StorageKey);
        if (flujo is null)
        {
            return Respuestas.Problema(StatusCodes.Status404NotFound, "No encontrado");
        }

        var etag = new EntityTagHeaderValue($"\"{d.Sha256}\"");
        var nombre = SanearNombre(d.NombreEnPublicacion);
        if (!enLinea || !PoliticaVisualizacion.PuedeVerseEnLinea(d.TipoValidado))
        {
            return Results.File(flujo, d.MimeType, nombre, enableRangeProcessing: true, entityTag: etag);
        }

        var h = ctx.Response.Headers;
        var disposicion = new ContentDispositionHeaderValue("inline");
        disposicion.SetHttpFileName(nombre);
        h.ContentDisposition = disposicion.ToString();
        h["X-Content-Type-Options"] = "nosniff";
        // El visor no usa iframe (PDF/SVG/video se abren en una pestana o con <img>/<video>): nadie puede enmarcarlo.
        h["X-Frame-Options"] = "DENY";
        h.ContentSecurityPolicy = d.TipoValidado == TiposArchivo.Svg ? CspSvg : "frame-ancestors 'none'";
        var tipo = d.TipoValidado == TiposArchivo.Csv && d.Codificacion is not null
            ? $"{d.MimeType}; charset={(d.Codificacion == Codificaciones.Windows1252 ? "windows-1252" : "utf-8")}"
            : d.MimeType;
        return Results.File(flujo, tipo, fileDownloadName: null, enableRangeProcessing: true, entityTag: etag);
    }

    /// <summary>Quita rutas, caracteres de control, comillas y separadores; limita el largo. Results.File codifica filename*.</summary>
    public static string SanearNombre(string? nombre)
    {
        var solo = Path.GetFileName((nombre ?? string.Empty).Replace('\\', '/'));
        var limpio = new string(solo.Where(c => !char.IsControl(c) && c is not ('"' or ';' or '\\' or '/' or '%')).ToArray()).Trim();
        if (limpio.Length > 150)
        {
            limpio = limpio[^150..];
        }

        return limpio.Length == 0 ? "archivo" : limpio;
    }
}
