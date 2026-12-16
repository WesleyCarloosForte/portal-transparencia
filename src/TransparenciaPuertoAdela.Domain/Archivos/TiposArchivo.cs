namespace TransparenciaPuertoAdela.Domain.Archivos;

/// <summary>Tipos validados por contenido (no por extension).</summary>
public static class TiposArchivo
{
    public const string Pdf = "pdf";
    public const string Csv = "csv";
    public const string Xls = "xls";
    public const string Xlsx = "xlsx";
    public const string Png = "png";
    public const string Jpeg = "jpeg";

    public static readonly IReadOnlyList<string> Todos = [Pdf, Csv, Xls, Xlsx, Png, Jpeg];
}
