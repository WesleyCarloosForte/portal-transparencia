using System.Net;

namespace TransparenciaPuertoAdela.Importer.Tests;

public class SafeFetcherTests
{
    [Theory]
    [InlineData("http://10.0.0.5/secret")]
    [InlineData("http://127.0.0.1:8080/")]
    [InlineData("http://169.254.169.254/latest/meta-data/")]
    [InlineData("http://[::1]/")]
    [InlineData("http://[fd00::1]/")]
    public async Task Redirect_to_private_ip_literal_is_blocked(string target)
    {
        var h = new StubHandler(r => r.RequestUri!.Host == "example.gov.py" ? TestKit.Redirect(target) : TestKit.Text("LEAK"));
        var (f, _) = TestKit.Fetcher(h);
        var ex = await Assert.ThrowsAsync<FetchException>(() => f.FetchAsync(new Uri("https://example.gov.py/a"), HttpMethod.Get, true, default));
        Assert.Equal("ssrf_bloqueado", ex.Code);
        Assert.Single(h.Requests); // el destino interno jamás se solicitó
    }

    [Fact]
    public async Task Allowed_host_resolving_to_private_ip_is_blocked_before_request()
    {
        var dns = new FakeDnsResolver();
        dns.Map["example.gov.py"] = [IPAddress.Parse("192.168.1.10")];
        var h = new StubHandler(_ => TestKit.Text("x"));
        var (f, _) = TestKit.Fetcher(h, dns);
        var ex = await Assert.ThrowsAsync<FetchException>(() => f.FetchAsync(new Uri("https://example.gov.py/a"), HttpMethod.Get, true, default));
        Assert.Equal("ssrf_bloqueado", ex.Code);
        Assert.Empty(h.Requests);
    }

    [Fact]
    public async Task Redirect_to_host_resolving_private_via_allowlisted_alias_is_blocked()
    {
        var dns = TestKit.Dns("example.gov.py");
        dns.Map["www.example.gov.py"] = [IPAddress.Parse("10.9.9.9")];
        var h = new StubHandler(r => TestKit.Redirect("https://www.example.gov.py/z"));
        var (f, _) = TestKit.Fetcher(h, dns, allowWww: true);
        var ex = await Assert.ThrowsAsync<FetchException>(() => f.FetchAsync(new Uri("https://example.gov.py/a"), HttpMethod.Get, true, default));
        Assert.Equal("ssrf_bloqueado", ex.Code);
        Assert.Single(h.Requests);
    }

    [Fact]
    public async Task Redirect_to_foreign_host_is_out_of_allowlist()
    {
        var h = new StubHandler(_ => TestKit.Redirect("https://evil.com/x"));
        var (f, _) = TestKit.Fetcher(h);
        var ex = await Assert.ThrowsAsync<FetchException>(() => f.FetchAsync(new Uri("https://example.gov.py/a"), HttpMethod.Get, true, default));
        Assert.Equal("fuera_de_allowlist", ex.Code);
    }

    [Fact]
    public async Task Redirect_to_non_http_scheme_rejected()
    {
        var h = new StubHandler(_ => TestKit.Redirect("file:///etc/passwd"));
        var (f, _) = TestKit.Fetcher(h);
        var ex = await Assert.ThrowsAsync<FetchException>(() => f.FetchAsync(new Uri("https://example.gov.py/a"), HttpMethod.Get, true, default));
        Assert.Equal("esquema_no_permitido", ex.Code);
    }

    [Fact]
    public async Task Allowed_redirect_followed_and_final_url_reported()
    {
        var h = new StubHandler(r => r.RequestUri!.AbsolutePath == "/a" ? TestKit.Redirect("/b") : TestKit.Text("ok"));
        var (f, _) = TestKit.Fetcher(h);
        var res = await f.FetchAsync(new Uri("https://example.gov.py/a"), HttpMethod.Get, true, default);
        Assert.Equal("https://example.gov.py/b", res.FinalUrl.AbsoluteUri);
        Assert.Equal(200, res.StatusCode);
    }

    [Fact]
    public async Task More_than_five_redirects_fail()
    {
        var n = 0;
        var h = new StubHandler(_ => TestKit.Redirect("/r" + n++));
        var (f, _) = TestKit.Fetcher(h);
        var ex = await Assert.ThrowsAsync<FetchException>(() => f.FetchAsync(new Uri("https://example.gov.py/a"), HttpMethod.Get, true, default));
        Assert.Equal("demasiadas_redirecciones", ex.Code);
        Assert.Equal(6, h.Requests.Count);
    }

    [Fact]
    public async Task Body_over_limit_fails_even_without_content_length()
    {
        var h = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new MemoryStream(new byte[2000])) });
        var (f, _) = TestKit.Fetcher(h, maxBytes: 1000);
        var ex = await Assert.ThrowsAsync<FetchException>(() => f.FetchAsync(new Uri("https://example.gov.py/a"), HttpMethod.Get, true, default));
        Assert.Equal("tamano_excedido", ex.Code);
    }

    [Fact]
    public async Task Declared_content_length_over_limit_fails()
    {
        var h = new StubHandler(_ => TestKit.Text(new string('a', 5000)));
        var (f, _) = TestKit.Fetcher(h, maxBytes: 1000);
        var ex = await Assert.ThrowsAsync<FetchException>(() => f.FetchAsync(new Uri("https://example.gov.py/a"), HttpMethod.Get, true, default));
        Assert.Equal("tamano_excedido", ex.Code);
    }

    [Fact]
    public async Task Body_at_limit_is_accepted()
    {
        var h = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new MemoryStream(new byte[1000])) });
        var (f, _) = TestKit.Fetcher(h, maxBytes: 1000);
        var res = await f.FetchAsync(new Uri("https://example.gov.py/a"), HttpMethod.Get, true, default);
        Assert.Equal(1000, res.Body!.Length);
    }

    [Fact]
    public async Task Timeout_reports_timeout_code()
    {
        var h = new StubHandler(async (_, ct) => { await Task.Delay(Timeout.Infinite, ct); return TestKit.Text("x"); });
        var (f, _) = TestKit.Fetcher(h, timeout: TimeSpan.FromMilliseconds(100));
        var ex = await Assert.ThrowsAsync<FetchException>(() => f.FetchAsync(new Uri("https://example.gov.py/a"), HttpMethod.Get, true, default));
        Assert.Equal("timeout", ex.Code);
    }

    [Fact]
    public async Task Pause_applied_between_requests_not_before_first()
    {
        var h = new StubHandler(_ => TestKit.Text("x"));
        var (f, delay) = TestKit.Fetcher(h);
        for (var i = 0; i < 3; i++) await f.FetchAsync(new Uri("https://example.gov.py/a" + i), HttpMethod.Get, true, default);
        Assert.Equal(2, delay.Delays.Count);
        Assert.All(delay.Delays, d => Assert.Equal(TimeSpan.FromSeconds(2), d));
    }

    [Fact]
    public async Task Pause_also_applies_to_each_redirect_hop_and_honors_larger_crawl_delay()
    {
        var h = new StubHandler(r => r.RequestUri!.AbsolutePath == "/a" ? TestKit.Redirect("/b") : TestKit.Text("ok"));
        var (f, delay) = TestKit.Fetcher(h);
        f.CrawlDelay = TimeSpan.FromSeconds(7);
        await f.FetchAsync(new Uri("https://example.gov.py/a"), HttpMethod.Get, true, default);
        Assert.Equal([TimeSpan.FromSeconds(7)], delay.Delays);
    }

    [Fact]
    public async Task Concurrent_calls_are_serialized_to_one_request_at_a_time()
    {
        var h = new StubHandler(async (_, ct) => { await Task.Delay(20, ct); return TestKit.Text("x"); });
        var (f, _) = TestKit.Fetcher(h);
        await Task.WhenAll(Enumerable.Range(0, 5).Select(i => f.FetchAsync(new Uri("https://example.gov.py/a" + i), HttpMethod.Get, true, default)));
        Assert.Equal(1, h.MaxConcurrent);
    }

    [Fact]
    public async Task Filename_from_content_disposition_or_path()
    {
        var h = new StubHandler(r =>
        {
            var m = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([]) };
            if (r.RequestUri!.AbsolutePath == "/cd") m.Content.Headers.ContentDisposition = new("attachment") { FileName = "\"nomina enero.pdf\"" };
            return m;
        });
        var (f, _) = TestKit.Fetcher(h);
        Assert.Equal("nomina enero.pdf", (await f.FetchAsync(new Uri("https://example.gov.py/cd"), HttpMethod.Head, false, default)).Filename);
        Assert.Equal("x y.pdf", (await f.FetchAsync(new Uri("https://example.gov.py/d/x%20y.pdf"), HttpMethod.Head, false, default)).Filename);
    }
}
