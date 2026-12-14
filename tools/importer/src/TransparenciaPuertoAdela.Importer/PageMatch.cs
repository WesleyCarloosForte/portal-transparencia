using System.Text.Json.Serialization;

namespace TransparenciaPuertoAdela.Importer;

/// <summary>Aparición de un archivo en el HTML de una página. Todos los textos son NO confiables (vienen del sitio).</summary>
public sealed record PageMatch(
    [property: JsonPropertyName("page_url")] string PageUrl,
    [property: JsonPropertyName("match")] string Match,
    [property: JsonPropertyName("link_text")] string? LinkText,
    [property: JsonPropertyName("alt")] string? Alt,
    [property: JsonPropertyName("heading")] string? Heading,
    [property: JsonPropertyName("fecha")] string? Fecha,
    [property: JsonPropertyName("fecha_fuente")] string? FechaFuente);
