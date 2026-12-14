using System.Globalization;
using System.Text;

namespace TransparenciaPuertoAdela.Importer;

public sealed class InventoryRunner(CliOptions options, SafeFetcher fetcher, TimeProvider? time = null)
{
    private readonly TimeProvider _time = time ?? TimeProvider.System;

    public async Task<InventoryResult> RunAsync(CancellationToken ct)
    {
        var seed = new Uri(options.Seed);
        var ua = options.UserAgent;

        // 1. robots.txt antes de cualquier otra petición.
        var robotsResult = await FetchOrAbort(new Uri(seed, "/robots.txt"), HttpMethod.Get, true, "robots_no_disponible", ct, null);
        if (robotsResult.StatusCode is < 200 or > 299)
            throw new InventoryAbortException("robots_no_disponible", $"robots.txt respondió HTTP {robotsResult.StatusCode}; se detiene (conservador).");
        var robots = RobotsPolicy.Parse(Encoding.UTF8.GetString(robotsResult.Body ?? []));
        fetcher.CrawlDelay = robots.GetCrawlDelay(ua); // puede abortar con crawl_delay_excesivo
        if (!robots.IsAllowed(ua, seed.PathAndQuery))
            throw new InventoryAbortException("robots_denegado", $"robots.txt prohíbe {seed.PathAndQuery} para este User-Agent.");

        // 2. Página semilla.
        var page = await FetchOrAbort(seed, HttpMethod.Get, true, "semilla_no_disponible", ct, u => robots.IsAllowed(ua, u.PathAndQuery));
        if (page.StatusCode is 403 or 429)
            throw new InventoryAbortException("http_error", $"HTTP {page.StatusCode} en la semilla (posible control anti-bot); se detiene sin reintentar.");
        if (page.StatusCode is < 200 or > 299)
            throw new InventoryAbortException("http_error", $"La semilla respondió HTTP {page.StatusCode}.");
        var html = Encoding.UTF8.GetString(page.Body ?? []);

        // 3. Enlaces.
        var records = new List<ManifestRecord>();
        var first = new Dictionary<string, string>(StringComparer.Ordinal);
        var stopped = false;
        string? stoppedReason = null;
        var documents = 0;

        foreach (var link in HtmlLinkExtractor.Extract(html))
        {
            try
            {
                if (link.Href.StartsWith('#')) continue;
                var now = _time.GetUtcNow().UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
                ManifestRecord Rec(string url, string? error = null, string? dup = null, FetchResult? r = null, string? finalUrl = null) =>
                    new(options.Seed, url, finalUrl, link.Text, link.Context, r?.StatusCode, r?.ContentType, r?.ContentLength, r?.Filename, now, error, dup);

                if (!Uri.TryCreate(page.FinalUrl, link.Href, out var abs))
                {
                    records.Add(Rec(link.Href, "url_invalida"));
                    continue;
                }
                var isDoc = abs.Scheme is "http" or "https" && DocumentLinkClassifier.IsDocument(abs);
                if (isDoc) documents++;

                if (abs.Scheme is not ("http" or "https")) { records.Add(Rec(UrlNormalizer.Redact(abs.OriginalString), "esquema_no_permitido")); continue; }

                var key = UrlNormalizer.Normalize(abs);
                if (first.TryGetValue(key, out var dupOf)) { records.Add(Rec(UrlNormalizer.Redact(abs), dup: dupOf)); continue; }
                first[key] = key;

                var staticErr = fetcher.ClassifyStatic(abs);
                if (staticErr is not null) { records.Add(Rec(UrlNormalizer.Redact(abs), staticErr)); continue; }
                if (!isDoc) { records.Add(Rec(UrlNormalizer.Redact(abs))); continue; }
                if (stopped) { records.Add(Rec(UrlNormalizer.Redact(abs), "detenido_por_servidor")); continue; }
                if (!robots.IsAllowed(ua, abs.PathAndQuery)) { records.Add(Rec(UrlNormalizer.Redact(abs), "robots_denegado")); continue; }

                try
                {
                    bool RobotsOk(Uri u) => robots.IsAllowed(ua, u.PathAndQuery);
                    var r = await fetcher.FetchAsync(abs, HttpMethod.Head, false, ct, RobotsOk);
                    if (r.StatusCode is 405 or 501) r = await fetcher.FetchAsync(abs, HttpMethod.Get, false, ct, RobotsOk);
                    var err = r.StatusCode >= 400 ? "http_error" : null;
                    if (r.StatusCode is 403 or 429)
                    {
                        stopped = true;
                        stoppedReason = $"HTTP {r.StatusCode} en {UrlNormalizer.Redact(abs)}; se detiene el inventario sin reintentar.";
                    }
                    records.Add(Rec(UrlNormalizer.Redact(abs), err, null, r, UrlNormalizer.Redact(r.FinalUrl)));
                }
                catch (FetchException ex)
                {
                    records.Add(Rec(UrlNormalizer.Redact(abs), ex.Code));
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException and not InventoryAbortException)
            {
                records.Add(new ManifestRecord(options.Seed, link.Href, null, link.Text, link.Context, null, null, null, null,
                    _time.GetUtcNow().UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture), "error_inesperado", null));
            }
        }
        return new InventoryResult(records, fetcher.Log.ToList(), documents, stoppedReason);
    }

    private async Task<FetchResult> FetchOrAbort(Uri url, HttpMethod m, bool body, string abortCode, CancellationToken ct, Func<Uri, bool>? robotsAllows)
    {
        try { return await fetcher.FetchAsync(url, m, body, ct, robotsAllows); }
        catch (FetchException ex) { throw new InventoryAbortException(abortCode, $"{url.AbsolutePath}: {ex.Code} - {ex.Message}"); }
    }
}
