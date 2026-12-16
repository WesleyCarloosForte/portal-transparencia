namespace TransparenciaPuertoAdela.Importer;

public sealed record UrlCrossCheckResult(IReadOnlyList<string> SoloEnZip, IReadOnlyList<string> SoloEnSitio, int EnAmbos);

/// <summary>Cruce de dos conjuntos de URLs (normalizadas: esquema/host en minúsculas, sin fragmento).</summary>
public static class UrlCrossCheck
{
    public static UrlCrossCheckResult Compare(IEnumerable<string> zipUrls, IEnumerable<string> siteUrls)
    {
        var a = Index(zipUrls); var b = Index(siteUrls);
        var onlyA = a.Where(kv => !b.ContainsKey(kv.Key)).Select(kv => kv.Value).OrderBy(x => x, StringComparer.Ordinal).ToList();
        var onlyB = b.Where(kv => !a.ContainsKey(kv.Key)).Select(kv => kv.Value).OrderBy(x => x, StringComparer.Ordinal).ToList();
        return new UrlCrossCheckResult(onlyA, onlyB, a.Keys.Count(b.ContainsKey));
    }

    internal static string Key(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) ? UrlNormalizer.Normalize(u) : url;

    private static Dictionary<string, string> Index(IEnumerable<string> urls)
    {
        var d = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var u in urls) if (!string.IsNullOrWhiteSpace(u)) d.TryAdd(Key(u), u);
        return d;
    }
}
