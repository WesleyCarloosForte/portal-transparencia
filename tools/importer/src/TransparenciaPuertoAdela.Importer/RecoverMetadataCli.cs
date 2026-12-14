using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace TransparenciaPuertoAdela.Importer;

/// <summary>
/// recover-metadata --zip z --out dir --allow-host h [--max-pages 40] [--delay-ms 2000] [--offline-only]
/// Para las filas del inventario del zip sin título/año: junta datos offline y (salvo --offline-only) baja SOLO el HTML
/// de las páginas únicas que las enlazan. No descarga adjuntos. Respeta robots.txt y el límite de peticiones.
/// </summary>
public static class RecoverMetadataCli
{
    public static async Task<int> RunAsync(string[] args)
    {
        string? zip = null, outDir = null; var hosts = new List<string>();
        var maxPages = 40; var delay = CliParser.MinDelayMs; var offlineOnly = false;
        try
        {
            for (var i = 1; i < args.Length; i++)
                switch (args[i])
                {
                    case "--zip": zip = args[++i]; break;
                    case "--out": outDir = args[++i]; break;
                    case "--allow-host": hosts.Add(args[++i]); break;
                    case "--max-pages": maxPages = int.Parse(args[++i]); break;
                    case "--delay-ms": delay = int.Parse(args[++i]); break;
                    case "--offline-only": offlineOnly = true; break;
                    default: return Fail($"Opción desconocida: {args[i]}");
                }
        }
        catch (Exception ex) when (ex is IndexOutOfRangeException or FormatException) { return Fail("Argumento inválido o sin valor"); }
        if (zip is null || outDir is null || hosts.Count == 0) return Fail("--zip, --out y --allow-host son obligatorios");
        if (delay < CliParser.MinDelayMs) return Fail($"--delay-ms mínimo {CliParser.MinDelayMs}");
        if (maxPages < 1 || maxPages > 40) return Fail("--max-pages entre 1 y 40");
        var allow = new HostAllowlist(hosts, false);

        var rows = (await ZipInventoryRunner.ReadDeclaredAsync(zip)).Where(ZipInventoryRunner.RowNeedsReview).ToList();
        var items = new List<(Dictionary<string, string> Row, List<string> Pages)>();
        var pageSet = new List<string>();
        foreach (var r in rows)
        {
            var pages = new List<string>();
            if (r.TryGetValue("paginas", out var pj) && !string.IsNullOrWhiteSpace(pj))
                try { pages.AddRange(JsonDocument.Parse(pj).RootElement.EnumerateArray().Select(e => e.GetProperty("url").GetString()).OfType<string>()); }
                catch (JsonException) { }
            if (r.TryGetValue("attachment_page", out var ap) && !string.IsNullOrWhiteSpace(ap)) pages.Add(ap);
            pages = pages.Where(p => Uri.TryCreate(p, UriKind.Absolute, out var u) && u.Scheme == "https" && allow.IsAllowed(u.IdnHost)).Select(UrlCrossCheck.Key).Distinct().ToList();
            items.Add((r, pages));
            foreach (var p in pages) if (!pageSet.Contains(p)) pageSet.Add(p);
        }
        Console.WriteLine($"Filas a recuperar: {rows.Count}; páginas únicas: {pageSet.Count}");
        var consulted = new List<EvidencePage>();
        var pending = new List<string>();
        var html = new Dictionary<string, string>(StringComparer.Ordinal);
        Directory.CreateDirectory(outDir);
        var evidencePath = Path.Combine(outDir, "evidencia.json");
        if (File.Exists(evidencePath)) return Fail($"Ya existe {evidencePath}; use otro --out");

        if (!offlineOnly)
        {
            var guard = new SsrfGuard(new SystemDnsResolver());
            using var handler = PinnedConnectCallback.CreateHandler(guard);
            using var http = new HttpClient(handler, disposeHandler: false) { Timeout = Timeout.InfiniteTimeSpan };
            var fetcher = new SafeFetcher(http, guard, allow, new TaskDelayProvider(),
                new FetcherSettings(TimeSpan.FromMilliseconds(delay), TimeSpan.FromSeconds(15), 5 * 1024 * 1024, CliParser.DefaultUserAgent));
            const string ua = CliParser.DefaultUserAgent;
            try
            {
                var origin = new Uri(pageSet.Count > 0 ? pageSet[0] : "https://" + hosts[0] + "/");
                var rb = await fetcher.FetchAsync(new Uri(origin, "/robots.txt"), HttpMethod.Get, true, CancellationToken.None);
                if (rb.StatusCode is < 200 or > 299) { Console.Error.WriteLine($"DETENIDO: robots.txt HTTP {rb.StatusCode}"); return 1; }
                var robots = RobotsPolicy.Parse(Encoding.UTF8.GetString(rb.Body ?? []));
                fetcher.CrawlDelay = robots.GetCrawlDelay(ua);
                bool RobotsOk(Uri u) => robots.IsAllowed(ua, u.PathAndQuery);
                Directory.CreateDirectory(Path.Combine(outDir, "html"));
                var n = 0;
                foreach (var p in pageSet)
                {
                    if (n >= maxPages) { pending.Add(p); continue; }
                    var uri = new Uri(p);
                    if (!RobotsOk(uri)) { consulted.Add(new EvidencePage(p, null, "robots_denegado", null)); continue; }
                    n++;
                    try
                    {
                        var r = await fetcher.FetchAsync(uri, HttpMethod.Get, true, CancellationToken.None, RobotsOk);
                        string? file = null;
                        if (r.StatusCode is >= 200 and <= 299 && r.Body is { } body)
                        {
                            file = $"html/{n:D2}-{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(p)))[..8]}.html";
                            using (var fs = new FileStream(Path.Combine(outDir, file), FileMode.CreateNew, FileAccess.Write, FileShare.None)) fs.Write(body);
                            html[p] = Encoding.UTF8.GetString(body);
                        }
                        consulted.Add(new EvidencePage(p, r.StatusCode, r.StatusCode >= 400 ? "http_error" : null, file));
                        if (r.StatusCode is 403 or 429) { Console.Error.WriteLine($"DETENIDO: HTTP {r.StatusCode}; sin reintentos"); pending.AddRange(pageSet.Skip(pageSet.IndexOf(p) + 1)); break; }
                    }
                    catch (FetchException ex) { consulted.Add(new EvidencePage(p, null, ex.Code, null)); }
                }
                File.WriteAllText(Path.Combine(outDir, "requests.jsonl"), string.Concat(fetcher.Log.Select(e => JsonSerializer.Serialize(e, MetadataEvidence.Options).ReplaceLineEndings(" ") + "\n")), new UTF8Encoding(false));
            }
            catch (FetchException ex) { Console.Error.WriteLine($"DETENIDO [{ex.Code}]: {ex.Message}"); return 1; }
        }

        var evItems = items.Select(t =>
        {
            var url = t.Row.GetValueOrDefault("url", "");
            var matches = new List<PageMatch>();
            foreach (var p in t.Pages) if (html.TryGetValue(p, out var h)) matches.AddRange(PageMetadataExtractor.Extract(h, new Uri(p), url));
            return new EvidenceItem(url, ZipInventoryRunner.UploadMonth(url), ZipInventoryRunner.SectionsOf(t.Row.GetValueOrDefault("secciones")),
                string.IsNullOrWhiteSpace(t.Row.GetValueOrDefault("attachment_page")) ? null : t.Row["attachment_page"], t.Pages, matches);
        }).ToList();
        var json = JsonSerializer.Serialize(new EvidenceFile(consulted, pending, evItems), MetadataEvidence.Options);
        using (var fs = new FileStream(evidencePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        using (var w = new StreamWriter(fs, new UTF8Encoding(false))) w.Write(json);
        var ok = consulted.Count(c => c.Status is >= 200 and <= 299);
        Console.WriteLine($"Páginas consultadas: {consulted.Count(c => c.Status is not null || c.Error is not null)} (2xx: {ok}; con error: {consulted.Count - ok}); pendientes: {pending.Count}");
        Console.WriteLine($"Filas con al menos una coincidencia en HTML: {evItems.Count(i => i.Matches.Count > 0)} de {evItems.Count}");
        Console.WriteLine($"Evidencia escrita en: {Path.GetFullPath(outDir)}");
        return pending.Count > 0 ? 3 : 0;
    }

    private static int Fail(string m) { Console.Error.WriteLine($"Error: {m}"); return 2; }
}
