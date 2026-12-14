using System.Net;

namespace TransparenciaPuertoAdela.Importer.Tests;

public class InventoryRunnerTests
{
    private const string Seed = "https://example.gov.py/pagina/";
    private static readonly FixedTimeProvider Clock = new(new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero));

    private static StubHandler Site(string html, string robots = "User-agent: *\nDisallow:\n",
        Func<HttpRequestMessage, HttpResponseMessage?>? docs = null) =>
        new(r =>
        {
            var p = r.RequestUri!.AbsolutePath;
            if (p == "/robots.txt") return TestKit.Text(robots, type: "text/plain");
            if (p == "/pagina/") return TestKit.Text(html);
            if (docs?.Invoke(r) is { } d) return d;
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([1, 2, 3]) { Headers = { { "Content-Type", "application/pdf" } } } };
        });

    private static Task<InventoryResult> Run(StubHandler h, FakeDnsResolver? dns = null)
    {
        var (f, _) = TestKit.Fetcher(h, dns);
        return new InventoryRunner(TestKit.Options(Seed), f, Clock).RunAsync(default);
    }

    [Fact]
    public async Task Robots_is_the_first_request_and_documents_get_HEAD_only()
    {
        var h = Site("<h2>Sec</h2><a href='/d/a.pdf'>A</a><a href='/otra-pagina'>pag</a>");
        var res = await Run(h);
        Assert.Equal(("GET", "https://example.gov.py/robots.txt"), h.Requests[0]);
        Assert.Equal(("GET", Seed), h.Requests[1]);
        Assert.Equal(("HEAD", "https://example.gov.py/d/a.pdf"), h.Requests[2]);
        Assert.Equal(3, h.Requests.Count); // la página enlazada no se rastrea
        var rec = res.Records[0];
        Assert.Equal(200, rec.HttpStatus);
        Assert.Equal("application/pdf", rec.ContentType);
        Assert.Equal("Sec", rec.Context);
        Assert.Equal("A", rec.LinkText);
        Assert.Equal("a.pdf", rec.Filename);
        Assert.Equal("2026-12-14T10:00:00Z", rec.DiscoveredAt);
        Assert.Equal(Seed, rec.SourcePage);
        Assert.Null(rec.Error);
        Assert.Null(res.Records[1].HttpStatus); // no documento: registrado sin solicitar
    }

    [Fact]
    public async Task Robots_that_disallows_seed_aborts_before_fetching_it()
    {
        var h = Site("<a href='/a.pdf'>a</a>", "User-agent: *\nDisallow: /pagina/\n");
        var ex = await Assert.ThrowsAsync<InventoryAbortException>(() => Run(h));
        Assert.Equal("robots_denegado", ex.Code);
        Assert.Single(h.Requests);
    }

    [Theory]
    [InlineData(404)]
    [InlineData(500)]
    public async Task Unreadable_robots_aborts(int status)
    {
        var h = new StubHandler(_ => TestKit.Text("", (HttpStatusCode)status));
        var ex = await Assert.ThrowsAsync<InventoryAbortException>(() => Run(h));
        Assert.Equal("robots_no_disponible", ex.Code);
        Assert.Single(h.Requests);
    }

    [Fact]
    public async Task Robots_network_error_aborts()
    {
        var h = new StubHandler(_ => throw new HttpRequestException("boom"));
        await Assert.ThrowsAsync<InventoryAbortException>(() => Run(h));
    }

    [Fact]
    public async Task Robots_disallowed_document_is_recorded_not_requested()
    {
        var h = Site("<a href='/privado/a.pdf'>a</a><a href='/ok/b.pdf'>b</a>", "User-agent: *\nDisallow: /privado/\n");
        var res = await Run(h);
        Assert.Equal("robots_denegado", res.Records[0].Error);
        Assert.DoesNotContain(h.Requests, r => r.Url.Contains("/privado/"));
        Assert.Null(res.Records[1].Error);
    }

    [Fact]
    public async Task Duplicates_marked_with_normalized_first_url_and_requested_once()
    {
        var h = Site("<a href='/d/a.pdf'>1</a><a href='/d/a.pdf#p2'>2</a><a href='HTTPS://EXAMPLE.gov.py/d/a.pdf'>3</a><a href='/d/b.pdf'>4</a>");
        var res = await Run(h);
        Assert.Null(res.Records[0].DuplicateOf);
        Assert.Equal("https://example.gov.py/d/a.pdf", res.Records[1].DuplicateOf);
        Assert.Equal("https://example.gov.py/d/a.pdf", res.Records[2].DuplicateOf);
        Assert.Null(res.Records[3].DuplicateOf);
        Assert.Equal(2, h.Requests.Count(r => r.Method == "HEAD"));
        Assert.Equal(2, res.Duplicates);
    }

    [Fact]
    public async Task Foreign_hosts_recorded_but_never_requested()
    {
        var h = Site("<a href='https://otro.com/x.pdf'>x</a><a href='http://10.0.0.1/y.pdf'>y</a><a href='mailto:a@b.c'>m</a><a href='javascript:void(0)'>j</a>");
        var res = await Run(h);
        Assert.Equal("fuera_de_allowlist", res.Records[0].Error);
        Assert.Equal("ssrf_bloqueado", res.Records[1].Error);
        Assert.Equal("esquema_no_permitido", res.Records[2].Error);
        Assert.Equal("esquema_no_permitido", res.Records[3].Error);
        Assert.Equal(2, h.Requests.Count);
    }

    [Fact]
    public async Task Link_errors_do_not_abort_the_batch()
    {
        var h = Site("<a href='/d/a.pdf'>a</a><a href='/d/b.pdf'>b</a><a href='/d/c.pdf'>c</a>", docs: r =>
            r.RequestUri!.AbsolutePath switch
            {
                "/d/a.pdf" => throw new HttpRequestException("reset"),
                "/d/b.pdf" => TestKit.Text("", HttpStatusCode.NotFound),
                _ => null
            });
        var res = await Run(h);
        Assert.Equal("error_de_red", res.Records[0].Error);
        Assert.Equal("http_error", res.Records[1].Error);
        Assert.Equal(404, res.Records[1].HttpStatus);
        Assert.Null(res.Records[2].Error);
        Assert.Equal(2, res.Errors);
        Assert.Equal(3, res.Documents);
    }

    [Fact]
    public async Task Head_405_falls_back_to_get_without_reading_body()
    {
        var h = Site("<a href='/d/a.pdf'>a</a>", docs: r => r.Method == HttpMethod.Head ? TestKit.Text("", HttpStatusCode.MethodNotAllowed) : null);
        var res = await Run(h);
        Assert.Equal(200, res.Records[0].HttpStatus);
        Assert.Equal(["HEAD", "GET"], h.Requests.Skip(2).Select(r => r.Method));
    }

    [Fact]
    public async Task Status_429_stops_remaining_document_requests()
    {
        var h = Site("<a href='/d/a.pdf'>a</a><a href='/d/b.pdf'>b</a>", docs: r =>
            r.RequestUri!.AbsolutePath == "/d/a.pdf" ? TestKit.Text("", HttpStatusCode.TooManyRequests) : null);
        var res = await Run(h);
        Assert.Equal(429, res.Records[0].HttpStatus);
        Assert.Equal("detenido_por_servidor", res.Records[1].Error);
        Assert.NotNull(res.StoppedReason);
        Assert.Equal(3, h.Requests.Count);
    }

    [Fact]
    public async Task Seed_403_aborts()
    {
        var h = new StubHandler(r => r.RequestUri!.AbsolutePath == "/robots.txt" ? TestKit.Text("") : TestKit.Text("", HttpStatusCode.Forbidden));
        var ex = await Assert.ThrowsAsync<InventoryAbortException>(() => Run(h));
        Assert.Equal("http_error", ex.Code);
    }

    [Fact]
    public async Task Seed_over_byte_limit_aborts()
    {
        var h = Site(new string('x', 3000));
        var (f, _) = TestKit.Fetcher(h, maxBytes: 2000);
        await Assert.ThrowsAsync<InventoryAbortException>(() => new InventoryRunner(TestKit.Options(Seed), f, Clock).RunAsync(default));
    }

    [Fact]
    public async Task Relative_links_resolved_against_seed()
    {
        var h = Site("<a href='x.pdf'>rel</a><a href='#top'>ancla</a>");
        var res = await Run(h);
        Assert.Single(res.Records);
        Assert.Equal("https://example.gov.py/pagina/x.pdf", res.Records[0].LinkUrl);
    }

    [Fact]
    public async Task Writes_jsonl_and_csv_with_nulls_and_escaping_and_refuses_overwrite()
    {
        var h = Site("<a href='/d/a.pdf'>Nómina, \"enero\"</a><a href='https://otro.com/z.pdf'>z</a>");
        var res = await Run(h);
        var dir = Path.Combine(Path.GetTempPath(), "imp-" + Guid.NewGuid());
        try
        {
            ManifestWriter.WriteAll(dir, res);
            var jsonl = File.ReadAllLines(Path.Combine(dir, "manifest.jsonl"));
            Assert.Equal(2, jsonl.Length);
            using var doc = System.Text.Json.JsonDocument.Parse(jsonl[1]);
            Assert.Equal(System.Text.Json.JsonValueKind.Null, doc.RootElement.GetProperty("http_status").ValueKind);
            Assert.Equal("fuera_de_allowlist", doc.RootElement.GetProperty("error").GetString());
            Assert.Equal(12, doc.RootElement.EnumerateObject().Count());
            var csv = File.ReadAllText(Path.Combine(dir, "manifest.csv"));
            Assert.StartsWith("source_page,link_url,final_url,link_text,context,http_status,content_type,content_length,filename,discovered_at,error,duplicate_of\r\n", csv);
            Assert.Contains("\"Nómina, \"\"enero\"\"\"", csv);
            Assert.True(File.Exists(Path.Combine(dir, "requests.jsonl")));
            Assert.Throws<IOException>(() => ManifestWriter.WriteAll(dir, res));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task Pause_between_all_requests_in_a_run()
    {
        var h = Site("<a href='/d/a.pdf'>a</a><a href='/d/b.pdf'>b</a>");
        var (f, delay) = TestKit.Fetcher(h);
        await new InventoryRunner(TestKit.Options(Seed), f, Clock).RunAsync(default);
        Assert.Equal(h.Requests.Count - 1, delay.Delays.Count);
        Assert.All(delay.Delays, d => Assert.True(d >= TimeSpan.FromSeconds(2)));
        Assert.Equal(1, h.MaxConcurrent);
    }

    [Fact]
    public async Task Crawl_delay_from_robots_raises_the_pause()
    {
        var h = Site("<a href='/d/a.pdf'>a</a>", "User-agent: *\nCrawl-delay: 10\n");
        var (f, delay) = TestKit.Fetcher(h);
        await new InventoryRunner(TestKit.Options(Seed), f, Clock).RunAsync(default);
        Assert.Equal(TimeSpan.FromSeconds(10), delay.Delays.Last());
    }
}
