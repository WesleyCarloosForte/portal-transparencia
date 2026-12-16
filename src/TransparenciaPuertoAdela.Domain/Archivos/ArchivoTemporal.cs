namespace TransparenciaPuertoAdela.Domain.Archivos;

/// <summary>Archivo recibido en disco temporal (aun sin validar ni confirmar).</summary>
public sealed class ArchivoTemporal(string ruta, string sha256, long tamanoBytes)
{
    public string Ruta { get; } = ruta;
    public string Sha256 { get; } = sha256;
    public long TamanoBytes { get; } = tamanoBytes;

    public FileStream Abrir() => new(Ruta, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
}
