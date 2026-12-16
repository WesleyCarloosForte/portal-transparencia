namespace TransparenciaPuertoAdela.Domain.Archivos;

/// <summary>Codificaciones admitidas para CSV.</summary>
public static class Codificaciones
{
    public const string Utf8 = "utf-8";
    public const string Utf8Bom = "utf-8-bom";
    public const string Windows1252 = "windows-1252";

    public static readonly IReadOnlyList<string> Todas = [Utf8, Utf8Bom, Windows1252];
}
