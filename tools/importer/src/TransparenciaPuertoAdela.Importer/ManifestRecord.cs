using System.Text.Json.Serialization;

namespace TransparenciaPuertoAdela.Importer;

/// <summary>Registro del manifiesto (docs/PLAN_DE_IMPORTACION.md §4). El orden define el de las columnas CSV.</summary>
public sealed record ManifestRecord(
    [property: JsonPropertyName("source_page")] string SourcePage,
    [property: JsonPropertyName("link_url")] string LinkUrl,
    [property: JsonPropertyName("final_url")] string? FinalUrl,
    [property: JsonPropertyName("link_text")] string? LinkText,
    [property: JsonPropertyName("context")] string? Context,
    [property: JsonPropertyName("http_status")] int? HttpStatus,
    [property: JsonPropertyName("content_type")] string? ContentType,
    [property: JsonPropertyName("content_length")] long? ContentLength,
    [property: JsonPropertyName("filename")] string? Filename,
    [property: JsonPropertyName("discovered_at")] string DiscoveredAt,
    [property: JsonPropertyName("error")] string? Error,
    [property: JsonPropertyName("duplicate_of")] string? DuplicateOf);
