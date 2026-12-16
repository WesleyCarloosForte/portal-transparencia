using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using TransparenciaPuertoAdela.Domain.Archivos.Csv;

namespace TransparenciaPuertoAdela.Api.Infraestructura;

/// <summary>
/// Cache en memoria acotada del separador y el total de filas de un CSV, con clave SHA-256 del archivo (mas la codificacion).
/// No guarda contenido ni decide autorizacion: el endpoint siempre valida publicacion/actividad/pertenencia antes de consultarla.
/// </summary>
public sealed class CacheVistaCsv(IOptions<OpcionesVistaCsv> opciones) : IDisposable
{
    private readonly MemoryCache _cache = new(new MemoryCacheOptions { SizeLimit = Math.Max(1, opciones.Value.CacheMaxEntradas) });

    public MetadatosCsv? Obtener(string sha256, string codificacion) =>
        _cache.TryGetValue(Clave(sha256, codificacion), out MetadatosCsv? m) ? m : null;

    public void Guardar(string sha256, string codificacion, MetadatosCsv m) =>
        _cache.Set(Clave(sha256, codificacion), m,
            new MemoryCacheEntryOptions { Size = 1, SlidingExpiration = TimeSpan.FromHours(1) });

    public void Dispose() => _cache.Dispose();

    private static string Clave(string sha256, string codificacion) => $"{sha256}:{codificacion}";
}
