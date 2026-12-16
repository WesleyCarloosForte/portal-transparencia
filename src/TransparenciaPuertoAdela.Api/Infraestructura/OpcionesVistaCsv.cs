namespace TransparenciaPuertoAdela.Api.Infraestructura;

/// <summary>Configuracion (seccion <c>VistaCsv</c>) de la vista tabular publica de CSV. La descarga no se ve afectada.</summary>
public sealed class OpcionesVistaCsv
{
    public const string Seccion = "VistaCsv";

    /// <summary>Tamano maximo guardado del archivo para mostrarlo como tabla (20 MB). Se comprueba antes de abrirlo.</summary>
    public long TamanoMaximoBytes { get; set; } = 20L * 1024 * 1024;

    /// <summary>Caracteres por celda; el resto se recorta con "…" solo en esta vista.</summary>
    public int MaxCaracteresCelda { get; set; } = 10_000;

    public int MaxColumnas { get; set; } = 500;

    /// <summary>Lecturas simultaneas de toda la API; al agotarse se responde 503 con Retry-After.</summary>
    public int ConcurrenciaMaxima { get; set; } = 4;

    public int ReintentarDespuesSegundos { get; set; } = 2;

    /// <summary>Entradas maximas de la cache (separador y total por huella SHA-256).</summary>
    public int CacheMaxEntradas { get; set; } = 500;
}
