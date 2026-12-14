using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;

namespace TransparenciaPuertoAdela.Importer;

/// <summary>
/// Única vía de salida a la red: 1 petición a la vez, pausa entre peticiones, timeout, límite de bytes,
/// allowlist y anti-SSRF en cada salto de redirección (manual).
/// </summary>
public sealed class SafeFetcher(
    HttpClient http,
    SsrfGuard ssrf,
    HostAllowlist allowlist,
    IDelayProvider delay,
    FetcherSettings settings,
    TimeProvider? time = null)
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly TimeProvider _time = time ?? TimeProvider.System;
    private int _requestCount;

    public TimeSpan? CrawlDelay { get; set; }
    public List<RequestLogEntry> Log { get; } = [];

    /// <summary>Chequeo sin red: esquema, IP literal y allowlist. Devuelve el código de error o null.</summary>
    public string? ClassifyStatic(Uri uri)
    {
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) return "esquema_no_permitido";
        if (!string.IsNullOrEmpty(uri.UserInfo)) return "url_con_credenciales";
        if (IPAddress.TryParse(uri.IdnHost.Trim('[', ']'), out var lit))
        {
            try { ssrf.ValidateLiteral(lit); }
            catch (FetchException) { return "ssrf_bloqueado"; }
        }
        if (!allowlist.IsAllowed(uri.IdnHost)) return "fuera_de_allowlist";
        // Solo puertos por defecto: 443 para https; http (80) únicamente como candidato a salto http→https (ver FetchAsync).
        var defaultPort = uri.Scheme == Uri.UriSchemeHttps ? 443 : 80;
        if (uri.Port != defaultPort || !uri.IsDefaultPort) return "puerto_no_permitido";
        return null;
    }

    private async Task ValidateAsync(Uri uri, CancellationToken ct)
    {
        var code = ClassifyStatic(uri);
        if (code is not null) throw new FetchException(code, $"{code}: {uri.Host}");
        if (!IPAddress.TryParse(uri.IdnHost.Trim('[', ']'), out _))
            await ssrf.ResolveAndValidateAsync(uri.IdnHost, ct);
    }

    /// <summary>Validación con timeout propio (cubre la resolución DNS).</summary>
    private async Task ValidateWithTimeoutAsync(Uri uri, CancellationToken ct)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(settings.Timeout);
        try { await ValidateAsync(uri, cts.Token); }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new FetchException("timeout", $"Timeout de {settings.Timeout.TotalSeconds}s en validación DNS");
        }
    }

    /// <param name="robotsAllows">Callback que evalúa robots.txt para cada URL de la cadena (incluye saltos de redirección).</param>
    public async Task<FetchResult> FetchAsync(Uri url, HttpMethod method, bool readBody, CancellationToken ct,
        Func<Uri, bool>? robotsAllows = null)
    {
        await _gate.WaitAsync(ct);
        try
        {
            var current = url;
            for (var hop = 0; hop <= settings.MaxRedirects; hop++)
            {
                if (robotsAllows is not null && !robotsAllows(current))
                    throw new FetchException("robots_denegado", $"robots.txt prohíbe {current.AbsolutePath}");
                await ValidateWithTimeoutAsync(current, ct);
                if (hop > 0 && current.Scheme == Uri.UriSchemeHttp)
                    throw new FetchException("esquema_no_permitido", $"Redirección hacia http no permitida: {current.Host}");
                if (_requestCount++ > 0)
                {
                    var wait = CrawlDelay is { } cd && cd > settings.Delay ? cd : settings.Delay;
                    await delay.DelayAsync(wait, ct);
                }
                var isHttp = current.Scheme == Uri.UriSchemeHttp;
                var (result, next) = await SendOnceAsync(current, method, isHttp ? false : readBody, ct);
                if (isHttp)
                {
                    // http solo vale como salto que redirige a https del mismo host.
                    if (next is null || next.Scheme != Uri.UriSchemeHttps
                        || !string.Equals(next.IdnHost, current.IdnHost, StringComparison.OrdinalIgnoreCase))
                        throw new FetchException("esquema_no_permitido", $"http sin redirección https del mismo host: {current.Host}");
                }
                if (result is not null) return result;
                if (hop == settings.MaxRedirects)
                    throw new FetchException("demasiadas_redirecciones", $"Más de {settings.MaxRedirects} redirecciones");
                current = next!;
            }
            throw new FetchException("demasiadas_redirecciones", "Redirecciones excedidas");
        }
        finally { _gate.Release(); }
    }

    private async Task<(FetchResult?, Uri?)> SendOnceAsync(Uri url, HttpMethod method, bool readBody, CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        int? status = null;
        string? error = null;
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(settings.Timeout);
        try
        {
            using var req = new HttpRequestMessage(method, url);
            req.Headers.TryAddWithoutValidation("User-Agent", settings.UserAgent);
            using var resp = await http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cts.Token);
            status = (int)resp.StatusCode;

            if (status is 301 or 302 or 303 or 307 or 308 && resp.Headers.Location is { } loc)
                return (null, loc.IsAbsoluteUri ? loc : new Uri(url, loc));

            var headers = resp.Content.Headers;
            if (headers.ContentLength is { } cl && readBody && cl > settings.MaxBytes)
                throw new FetchException("tamano_excedido", $"Content-Length {cl} > {settings.MaxBytes}");
            byte[]? body = null;
            if (readBody && resp.IsSuccessStatusCode) body = await ReadLimitedAsync(resp.Content, cts.Token);

            return (new FetchResult(status.Value, url, headers.ContentType?.ToString(), headers.ContentLength,
                ExtractFilename(headers.ContentDisposition, url), body), null);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            error = "timeout";
            throw new FetchException("timeout", $"Timeout de {settings.Timeout.TotalSeconds}s");
        }
        catch (HttpRequestException ex)
        {
            for (Exception? e = ex.InnerException; e is not null; e = e.InnerException)
                if (e is FetchException inner)
                {
                    error = inner.Code;
                    throw new FetchException(inner.Code, inner.Message);
                }
            error = "error_de_red";
            throw new FetchException("error_de_red", ex.Message);
        }
        catch (FetchException ex) { error = ex.Code; throw; }
        catch (IOException ex)
        {
            error = "error_de_red";
            throw new FetchException("error_de_red", ex.Message);
        }
        finally
        {
            Log.Add(new RequestLogEntry(_time.GetUtcNow(), method.Method, UrlNormalizer.Redact(url), status, sw.ElapsedMilliseconds, error));
        }
    }

    private async Task<byte[]> ReadLimitedAsync(HttpContent content, CancellationToken ct)
    {
        await using var s = await content.ReadAsStreamAsync(ct);
        using var ms = new MemoryStream();
        var buf = new byte[8192];
        int n;
        while ((n = await s.ReadAsync(buf, ct)) > 0)
        {
            if (ms.Length + n > settings.MaxBytes)
                throw new FetchException("tamano_excedido", $"Cuerpo supera {settings.MaxBytes} bytes");
            ms.Write(buf, 0, n);
        }
        return ms.ToArray();
    }

    private static string? ExtractFilename(ContentDispositionHeaderValue? cd, Uri url)
    {
        var name = cd?.FileNameStar ?? cd?.FileName;
        name = name?.Trim('"', ' ');
        if (string.IsNullOrEmpty(name))
        {
            var last = url.Segments.LastOrDefault()?.Trim('/');
            name = string.IsNullOrEmpty(last) ? null : Uri.UnescapeDataString(last);
        }
        return name;
    }
}
