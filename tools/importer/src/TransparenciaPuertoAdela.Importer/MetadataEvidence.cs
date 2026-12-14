using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TransparenciaPuertoAdela.Importer;

public sealed record EvidenceItem(
    [property: JsonPropertyName("url")] string Url,
    [property: JsonPropertyName("fecha_subida_wp")] string? FechaSubidaWp,
    [property: JsonPropertyName("secciones")] string? Secciones,
    [property: JsonPropertyName("attachment_page")] string? AttachmentPage,
    [property: JsonPropertyName("paginas")] IReadOnlyList<string> Paginas,
    [property: JsonPropertyName("matches")] IReadOnlyList<PageMatch> Matches);

public sealed record EvidencePage(
    [property: JsonPropertyName("url")] string Url,
    [property: JsonPropertyName("status")] int? Status,
    [property: JsonPropertyName("error")] string? Error,
    [property: JsonPropertyName("html_file")] string? HtmlFile);

public sealed record EvidenceFile(
    [property: JsonPropertyName("paginas_consultadas")] IReadOnlyList<EvidencePage> PaginasConsultadas,
    [property: JsonPropertyName("paginas_pendientes")] IReadOnlyList<string> PaginasPendientes,
    [property: JsonPropertyName("items")] IReadOnlyList<EvidenceItem> Items);

public static class MetadataEvidence
{
    public static readonly JsonSerializerOptions Options = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static IReadOnlyDictionary<string, IReadOnlyList<PageMatch>> Load(string path)
    {
        var f = JsonSerializer.Deserialize<EvidenceFile>(File.ReadAllText(path)) ?? throw new InvalidDataException("evidencia vacía");
        return f.Items.ToDictionary(i => i.Url, i => i.Matches, StringComparer.Ordinal);
    }
}
