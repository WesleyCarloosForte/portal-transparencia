using TransparenciaPuertoAdela.Domain.Archivos;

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
