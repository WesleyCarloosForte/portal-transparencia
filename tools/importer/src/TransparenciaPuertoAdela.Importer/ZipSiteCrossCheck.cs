using System.IO.Compression;
using System.Text;
using System.Text.Json;

namespace TransparenciaPuertoAdela.Importer;

public sealed record ZipSiteCrossCheckResult(
    string Page,
    bool PageInPaginasJson,
    int PaginasJson,
    int PaginasEnInventario,
    IReadOnlyList<string> PaginasInventarioFueraDePaginasJson,
    IReadOnlyList<string> PaginasJsonSinArchivosEnInventario,
    int UrlsZipParaLaPagina,
    int UrlsSitioParaLaPagina,
    UrlCrossCheckResult Cruce);

/// <summary>Cruza URLs del inventario del zip con paginas.json y con el manifest.jsonl de una corrida de una página.</summary>
public static class ZipSiteCrossCheck
{
    public static async Task<ZipSiteCrossCheckResult> RunAsync(string zipPath, string pageUrl, string siteManifestJsonl, CancellationToken ct = default)
    {
        string invCsv, pagesJson;
        using (var fs = new FileStream(zipPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        using (var zip = new ZipArchive(fs, ZipArchiveMode.Read))
        {
            invCsv = await ReadEntry(zip, "inventario.csv", ct);
            pagesJson = await ReadEntry(zip, "paginas.json", ct);
        }
        var siteLinks = new List<(string Page, string Link)>();
        foreach (var line in await File.ReadAllLinesAsync(siteManifestJsonl, ct))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            using var doc = JsonDocument.Parse(line);
            siteLinks.Add((doc.RootElement.GetProperty("source_page").GetString() ?? "", doc.RootElement.GetProperty("link_url").GetString() ?? ""));
        }
        var pages = JsonSerializer.Deserialize<Dictionary<string, string>>(pagesJson) ?? [];
        return Compute(invCsv, pages.Keys, pageUrl, siteLinks);
    }

    public static ZipSiteCrossCheckResult Compute(string inventoryCsv, IEnumerable<string> paginasJsonUrls, string pageUrl, IEnumerable<(string Page, string Link)> siteLinks)
    {
        var key = UrlCrossCheck.Key(pageUrl);
        var rows = CsvReader.ParseWithHeader(inventoryCsv);
        var zipForPage = new List<string>();
        var invPages = new HashSet<string>(StringComparer.Ordinal);
        foreach (var r in rows)
        {
            var url = r.GetValueOrDefault("url", "");
            var pagesOfRow = PagesOf(r.GetValueOrDefault("paginas", ""));
            foreach (var p in pagesOfRow) invPages.Add(UrlCrossCheck.Key(p));
            if (pagesOfRow.Any(p => UrlCrossCheck.Key(p) == key)) zipForPage.Add(url);
        }
        var pj = new HashSet<string>(paginasJsonUrls.Select(UrlCrossCheck.Key), StringComparer.Ordinal);
        var site = siteLinks.Where(l => UrlCrossCheck.Key(l.Page) == key).Select(l => l.Link).ToList();
        return new ZipSiteCrossCheckResult(
            pageUrl, pj.Contains(key), pj.Count, invPages.Count,
            invPages.Where(p => !pj.Contains(p)).OrderBy(x => x, StringComparer.Ordinal).ToList(),
            pj.Where(p => !invPages.Contains(p)).OrderBy(x => x, StringComparer.Ordinal).ToList(),
            zipForPage.Distinct().Count(), site.Distinct().Count(),
            UrlCrossCheck.Compare(zipForPage, site));
    }

    private static List<string> PagesOf(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try
        {
            using var d = JsonDocument.Parse(json);
            return d.RootElement.EnumerateArray()
                .Select(e => e.TryGetProperty("url", out var u) ? u.GetString() : null).OfType<string>().ToList();
        }
        catch (JsonException) { return []; }
    }

    private static async Task<string> ReadEntry(ZipArchive zip, string name, CancellationToken ct)
    {
        var e = zip.GetEntry(name) ?? throw new InvalidDataException($"El zip no contiene {name}");
        using var s = e.Open();
        using var r = new StreamReader(s, new UTF8Encoding(false), true);
        return await r.ReadToEndAsync(ct);
    }
}
