using System.Net;
using System.Text;

namespace TransparenciaPuertoAdela.Importer.Tests;

public static class TestKit
{
    public static readonly IPAddress PublicIp = IPAddress.Parse("93.184.216.34");

    public static FakeDnsResolver Dns(params string[] hosts)
    {
        var d = new FakeDnsResolver();
        foreach (var h in hosts) d.Map[h] = [PublicIp];
        return d;
    }

    public static HttpResponseMessage Text(string body, HttpStatusCode code = HttpStatusCode.OK, string type = "text/html") =>
        new(code) { Content = new StringContent(body, Encoding.UTF8, type) };

    public static HttpResponseMessage Redirect(string to) =>
        new(HttpStatusCode.Found) { Headers = { Location = new Uri(to, UriKind.RelativeOrAbsolute) } };

    public static (SafeFetcher Fetcher, RecordingDelayProvider Delay) Fetcher(
        HttpMessageHandler handler, FakeDnsResolver? dns = null, string[]? hosts = null,
        TimeSpan? timeout = null, long maxBytes = 5_000_000, bool allowWww = false, int maxRedirects = 5)
    {
        var delay = new RecordingDelayProvider();
        var f = new SafeFetcher(new HttpClient(handler), new SsrfGuard(dns ?? Dns("example.gov.py")),
            new HostAllowlist(hosts ?? ["example.gov.py"], allowWww), delay,
            new FetcherSettings(TimeSpan.FromSeconds(2), timeout ?? TimeSpan.FromSeconds(5), maxBytes, "UA-Test/1.0", maxRedirects));
        return (f, delay);
    }

    public static CliOptions Options(string seed = "https://example.gov.py/pagina/") =>
        new(seed, ["example.gov.py"], false, "out", 2000, 5, 5_000_000, "UA-Test/1.0", false);
}
