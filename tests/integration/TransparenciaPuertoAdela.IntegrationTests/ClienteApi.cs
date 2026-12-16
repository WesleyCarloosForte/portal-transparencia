using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TransparenciaPuertoAdela.IntegrationTests;

/// <summary>Cliente HTTP con cookies y manejo de CSRF (doble envio) como lo haria la SPA.</summary>
public sealed class ClienteApi : IDisposable
{
    private readonly HttpClient _http;
    private string? _tokenCsrf;

    public ClienteApi(WebApplicationFactory<Program> fabrica)
    {
        _http = fabrica.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = true,
            AllowAutoRedirect = false,
        });
    }

    public async Task<HttpResponseMessage> GetAsync(string url)
    {
        var r = await _http.GetAsync(url);
        CapturarToken(r);
        return r;
    }

    /// <summary>GET con cabecera Range (bytes desde-hasta).</summary>
    public async Task<HttpResponseMessage> GetConRangoAsync(string url, long desde, long hasta)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(desde, hasta);
        var r = await _http.SendAsync(req);
        CapturarToken(r);
        return r;
    }

    public async Task<HttpResponseMessage> PostAsync(string url, object? cuerpo = null, bool conCsrf = true)
    {
        if (conCsrf && _tokenCsrf is null)
        {
            (await GetAsync("/api/auth/csrf")).EnsureSuccessStatusCode();
        }

        using var req = new HttpRequestMessage(HttpMethod.Post, url);
        if (cuerpo is not null)
        {
            req.Content = JsonContent.Create(cuerpo);
        }

        if (conCsrf)
        {
            req.Headers.Add("X-XSRF-TOKEN", _tokenCsrf);
        }

        var r = await _http.SendAsync(req);
        CapturarToken(r);
        return r;
    }

    public Task<HttpResponseMessage> PutAsync(string url, object? cuerpo = null, bool conCsrf = true) =>
        EnviarJsonAsync(HttpMethod.Put, url, cuerpo, conCsrf);

    private async Task<HttpResponseMessage> EnviarJsonAsync(HttpMethod metodo, string url, object? cuerpo, bool conCsrf)
    {
        if (conCsrf && _tokenCsrf is null)
        {
            (await GetAsync("/api/auth/csrf")).EnsureSuccessStatusCode();
        }

        using var req = new HttpRequestMessage(metodo, url);
        if (cuerpo is not null)
        {
            req.Content = JsonContent.Create(cuerpo);
        }

        if (conCsrf)
        {
            req.Headers.Add("X-XSRF-TOKEN", _tokenCsrf);
        }

        var r = await _http.SendAsync(req);
        CapturarToken(r);
        return r;
    }

    /// <summary>Carga multipart con el campo "archivo" y campos de texto opcionales.</summary>
    public async Task<HttpResponseMessage> SubirAsync(byte[] contenido, string nombre, bool conCsrf = true,
        IDictionary<string, string>? campos = null)
    {
        if (conCsrf && _tokenCsrf is null)
        {
            (await GetAsync("/api/auth/csrf")).EnsureSuccessStatusCode();
        }

        using var form = new MultipartFormDataContent();
        var parte = new ByteArrayContent(contenido);
        parte.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
        form.Add(parte, "archivo", nombre);
        foreach (var (k, v) in campos ?? new Dictionary<string, string>())
        {
            form.Add(new StringContent(v), k);
        }

        using var req = new HttpRequestMessage(HttpMethod.Post, "/api/admin/archivos") { Content = form };
        if (conCsrf)
        {
            req.Headers.Add("X-XSRF-TOKEN", _tokenCsrf);
        }

        var r = await _http.SendAsync(req);
        CapturarToken(r);
        return r;
    }

    public Task<HttpResponseMessage> LoginAsync(string email, string password, string? codigoMfa = null) =>
        PostAsync("/api/auth/login", new { email, password, codigoMfa });

    public void Dispose() => _http.Dispose();

    private void CapturarToken(HttpResponseMessage r)
    {
        if (!r.Headers.TryGetValues("Set-Cookie", out var cookies))
        {
            return;
        }

        foreach (var c in cookies.Where(c => c.StartsWith("XSRF-TOKEN=", StringComparison.Ordinal)))
        {
            _tokenCsrf = Uri.UnescapeDataString(c["XSRF-TOKEN=".Length..].Split(';')[0]);
        }
    }
}
