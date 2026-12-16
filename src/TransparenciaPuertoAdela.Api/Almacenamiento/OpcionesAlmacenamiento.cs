namespace TransparenciaPuertoAdela.Api.Almacenamiento;

public sealed class OpcionesAlmacenamiento
{
    public const string Seccion = "Almacenamiento";

    /// <summary>Carpeta privada fuera del webroot (volumen propio en compose).</summary>
    public string RutaRaiz { get; set; } = "/var/lib/portal/archivos";

    /// <summary>Tope por archivo. nginx usa este valor mas el sobrante del multipart (<c>client_max_body_size</c>).</summary>
    public long TamanoMaximoBytes { get; set; } = 200L * 1024 * 1024;
}
