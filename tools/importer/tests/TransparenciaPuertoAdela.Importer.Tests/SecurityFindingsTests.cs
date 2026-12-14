using System.Globalization;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace TransparenciaPuertoAdela.Importer.Tests;

/// <summary>Pruebas de los hallazgos de seguridad corregidos en el importador (OR1-QA).</summary>
public class SecurityFindingsTests
{
    private const string UA = "TransparenciaPuertoAdela-Inventario/0.1 (+contacto: PENDIENTE)";
    private static readonly FixedTimeProvider Clock = new(new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero));

    // ---------- 1. Puertos y esquema ----------

    [Theory]
    [InlineData("https://example.gov.py:8080/x.pdf")]
    [InlineData("https://example.gov.py:22/x.pdf")]
    [InlineData("https://example.gov.py:80/x.pdf")]
    public async Task Https_with_non_default_port_is_rejected_without_request(string url)
    {
        var h = new StubHandler(_ => TestKit.Text("x"));
        var (f, _) = TestKit.Fetcher(h);
        var ex = await Assert.ThrowsAsync<FetchException>(() => f.FetchAsync(new Uri(url), HttpMethod.Get, true, default));
        Assert.Equal("puerto_no_permitido", ex.Code);
        Assert.Empty(h.Requests);
    }

    [Theory]
    [InlineData("http://example.gov.py:22/x.pdf")]
    [InlineData("http://example.gov.py:8080/x.pdf")]
    public void Classify_static_rejects_http_non_default_port(string url)
    {
        var (f, _) = TestKit.Fetcher(new StubHandler(_ => TestKit.Text("x")));
        Assert.Equal("puerto_no_permitido", f.ClassifyStatic(new Uri(url)));
    }

    [Fact]
    public async Task Http_without_redirect_to_https_is_rejected()
    {
        var h = new StubHandler(_ => TestKit.Text("contenido"));
        var (f, _) = TestKit.Fetcher(h);
        var ex = await Assert.ThrowsAsync<FetchException>(() => f.FetchAsync(new Uri("http://example.gov.py/x.pdf"), HttpMethod.Get, true, default));
        Assert.Equal("esquema_no_permitido", ex.Code);
    }

    [Fact]
    public async Task Http_redirecting_to_https_same_host_is_accepted()
    {
        var h = new StubHandler(r => r.RequestUri!.Scheme == "http" ? TestKit.Redirect("https://example.gov.py/x.pdf") : TestKit.Text("ok"));
        var (f, _) = TestKit.Fetcher(h);
        var res = await f.FetchAsync(new Uri("http://example.gov.py/x.pdf"), HttpMethod.Get, true, default);
        Assert.Equal(200, res.StatusCode);
        Assert.Equal("https://example.gov.py/x.pdf", res.FinalUrl.AbsoluteUri);
        Assert.Equal("ok", Encoding.UTF8.GetString(res.Body!));
    }

    [Fact]
    public async Task Http_redirecting_to_https_other_host_is_rejected()
    {
        var h = new StubHandler(_ => TestKit.Redirect("https://otro.gov.py/x.pdf"));
        var (f, _) = TestKit.Fetcher(h, TestKit.Dns("example.gov.py", "otro.gov.py"), ["example.gov.py", "otro.gov.py"]);
        var ex = await Assert.ThrowsAsync<FetchException>(() => f.FetchAsync(new Uri("http://example.gov.py/x.pdf"), HttpMethod.Get, true, default));
        Assert.Equal("esquema_no_permitido", ex.Code);
    }

    [Fact]
    public async Task Https_redirecting_to_http_is_rejected()
    {
        var h = new StubHandler(r => r.RequestUri!.Scheme == "https" ? TestKit.Redirect("http://example.gov.py/x.pdf") : TestKit.Text("LEAK"));
        var (f, _) = TestKit.Fetcher(h);
        var ex = await Assert.ThrowsAsync<FetchException>(() => f.FetchAsync(new Uri("https://example.gov.py/x.pdf"), HttpMethod.Get, true, default));
        Assert.Equal("esquema_no_permitido", ex.Code);
        Assert.Single(h.Requests); // el salto http jamás se solicitó
    }

    // ---------- 2. CSV injection ----------

    private static ManifestRecord Rec(string? text, string? ctx = null) =>
        new("https://example.gov.py/p/", "https://example.gov.py/a.pdf", null, text, ctx, null, null, null, null, "2026-12-14T10:00:00Z", null, null);

    [Fact]
    public void Csv_neutralizes_hyperlink_formula_and_quotes_it()
    {
        var csv = ManifestWriter.ToCsv([Rec("=HYPERLINK(\"http://x\",\"y\")")]);
        Assert.Contains(",\"'=HYPERLINK(\"\"http://x\"\",\"\"y\"\")\",", csv);
        Assert.DoesNotContain(",=HYPERLINK", csv);
        Assert.DoesNotContain(",\"=HYPERLINK", csv);
    }

    [Theory]
    [InlineData("+cmd|' /C calc'!A0,x")]
    [InlineData("-2+3,x")]
    [InlineData("@SUM(1,1)")]
    [InlineData("\tprefijo tab")]
    [InlineData("\rprefijo cr")]
    public void Csv_prefixes_apostrophe_on_dangerous_leading_chars_and_quotes(string value)
    {
        var csv = ManifestWriter.ToCsv([Rec(value)]);
        var expected = "\"'" + value.Replace("\"", "\"\"") + "\"";
        Assert.Contains("," + expected + ",", csv);
    }

    [Theory]
    [InlineData("+595")]
    [InlineData("-x")]
    [InlineData("@usuario")]
    [InlineData("=1+1")]
    public void Csv_prefixes_apostrophe_even_without_special_chars(string value)
    {
        var csv = ManifestWriter.ToCsv([Rec(value)]);
        Assert.Contains(",'" + value + ",", csv);
    }

    [Fact]
    public void Csv_context_column_is_also_neutralized()
    {
        var csv = ManifestWriter.ToCsv([Rec("ok", "=1+1")]);
        Assert.Contains(",ok,'=1+1,", csv);
    }

    // ---------- 3. Límite de bytes en streaming ----------

    [Fact]
    public async Task Non_seekable_stream_without_content_length_over_limit_fails_early()
    {
        var stream = new EndlessZeroStream();
        var h = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(stream) });
        var (f, _) = TestKit.Fetcher(h, maxBytes: 10_000);
        var ex = await Assert.ThrowsAsync<FetchException>(() => f.FetchAsync(new Uri("https://example.gov.py/a.pdf"), HttpMethod.Get, true, default));
        Assert.Equal("tamano_excedido", ex.Code);
        Assert.True(stream.Produced < 10_000 + 2 * 65_536, $"Se leyeron {stream.Produced} bytes: no cortó en streaming");
    }

    [Fact]
    public async Task Stream_without_content_length_under_limit_is_read()
    {
        var content = new StreamContent(new NonSeekable(new byte[500]));
        Assert.Null(content.Headers.ContentLength);
        var h = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        var (f, _) = TestKit.Fetcher(h, maxBytes: 10_000);
        var res = await f.FetchAsync(new Uri("https://example.gov.py/a.pdf"), HttpMethod.Get, true, default);
        Assert.Equal(500, res.Body!.Length);
    }

    [Fact]
    public async Task Gzip_limit_applies_to_decompressed_bytes()
    {
        using var server = new LocalTlsServer("Content-Encoding: gzip\r\n", Gzip(new byte[1_000_000]));
        Assert.True(Gzip(new byte[1_000_000]).Length < 10_000); // comprimido cabe; descomprimido no
        var (f, _) = TestKit.Fetcher(new HttpClientHandlerAdapter(server.CreateClientHandler()), maxBytes: 10_000);
        var ex = await Assert.ThrowsAsync<FetchException>(() => f.FetchAsync(new Uri("https://example.gov.py/a.pdf"), HttpMethod.Get, true, default));
        Assert.Equal("tamano_excedido", ex.Code);
    }

    [Fact]
    public async Task Gzip_within_limit_after_decompression_is_accepted()
    {
        using var server = new LocalTlsServer("Content-Encoding: gzip\r\n", Gzip(new byte[5_000]));
        var (f, _) = TestKit.Fetcher(new HttpClientHandlerAdapter(server.CreateClientHandler()), maxBytes: 10_000);
        var res = await f.FetchAsync(new Uri("https://example.gov.py/a.pdf"), HttpMethod.Get, true, default);
        Assert.Equal(5_000, res.Body!.Length);
    }

    private static byte[] Gzip(byte[] data)
    {
        using var ms = new MemoryStream();
        using (var gz = new GZipStream(ms, CompressionLevel.SmallestSize, true)) gz.Write(data);
        return ms.ToArray();
    }

    private sealed class NonSeekable(byte[] data) : Stream
    {
        private readonly MemoryStream _ms = new(data);
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] b, int o, int c) => _ms.Read(b, o, c);
        public override long Seek(long o, SeekOrigin s) => throw new NotSupportedException();
        public override void SetLength(long v) => throw new NotSupportedException();
        public override void Write(byte[] b, int o, int c) => throw new NotSupportedException();
    }

    /// <summary>Envuelve un SocketsHttpHandler como HttpMessageHandler para TestKit.Fetcher.</summary>
    private sealed class HttpClientHandlerAdapter(HttpMessageHandler inner) : DelegatingHandler(inner);

    // ---------- 4. Integración real con SocketsHttpHandler + PinnedConnectCallback ----------

    private sealed class RebindingResolver(params IPAddress[] afterFirst) : IDnsResolver
    {
        private int _calls;
        public int Calls => _calls;
        public Task<IPAddress[]> ResolveAsync(string host, CancellationToken ct) =>
            Task.FromResult(Interlocked.Increment(ref _calls) == 1 ? new[] { TestKit.PublicIp } : afterFirst);
    }

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("10.0.0.1")]
    [InlineData("169.254.169.254")]
    public async Task Dns_rebinding_between_validation_and_connect_is_blocked_as_ssrf(string rebound)
    {
        var resolver = new RebindingResolver(IPAddress.Parse(rebound));
        var guard = new SsrfGuard(resolver); // loopback NO permitido
        using var handler = PinnedConnectCallback.CreateHandler(guard);
        using var http = new HttpClient(handler, disposeHandler: false) { Timeout = Timeout.InfiniteTimeSpan };
        var fetcher = new SafeFetcher(http, guard, new HostAllowlist(["example.gov.py"]), new RecordingDelayProvider(),
            new FetcherSettings(TimeSpan.Zero, TimeSpan.FromSeconds(10), 1_000_000, "UA-Test/1.0"));
        var ex = await Assert.ThrowsAsync<FetchException>(() => fetcher.FetchAsync(new Uri("https://example.gov.py/a.pdf"), HttpMethod.Get, true, default));
        Assert.Equal("ssrf_bloqueado", ex.Code);
        Assert.NotEqual("error_de_red", ex.Code);
        Assert.True(resolver.Calls >= 2, "La validación debe repetirse al conectar");
        Assert.Equal("ssrf_bloqueado", fetcher.Log.Single().Error);
    }

    [Fact]
    public async Task Connect_to_loopback_fails_when_loopback_not_allowed()
    {
        using var server = new RawHttpServer();
        var guard = new SsrfGuard(new FakeDnsResolver());
        using var handler = PinnedConnectCallback.CreateHandler(guard);
        using var http = new HttpClient(handler, disposeHandler: false);
        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => http.GetAsync($"http://127.0.0.1:{server.Port}/"));
        var inner = ex.InnerException as FetchException;
        Assert.NotNull(inner);
        Assert.Equal("ssrf_bloqueado", inner!.Code);
        Assert.Equal(0, server.Accepted);
    }

    [Fact]
    public async Task Connect_to_loopback_works_when_allowed_for_tests()
    {
        using var server = new RawHttpServer();
        var guard = new SsrfGuard(new FakeDnsResolver(), allowLoopbackForTests: true);
        using var handler = PinnedConnectCallback.CreateHandler(guard);
        using var http = new HttpClient(handler, disposeHandler: false);
        var resp = await http.GetAsync($"http://127.0.0.1:{server.Port}/");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal("hola", await resp.Content.ReadAsStringAsync());
        Assert.Equal(1, server.Accepted);
    }

    [Fact]
    public async Task Hostname_resolving_to_loopback_is_blocked_when_not_allowed_and_allowed_when_flagged()
    {
        using var server = new RawHttpServer();
        var dns = new FakeDnsResolver();
        dns.Map["interno.example"] = [IPAddress.Loopback];

        var blocked = new SsrfGuard(dns);
        using (var h1 = PinnedConnectCallback.CreateHandler(blocked))
        using (var c1 = new HttpClient(h1, disposeHandler: false))
        {
            var ex = await Assert.ThrowsAsync<HttpRequestException>(() => c1.GetAsync($"http://interno.example:{server.Port}/"));
            Assert.Equal("ssrf_bloqueado", Assert.IsType<FetchException>(ex.InnerException).Code);
        }
        Assert.Equal(0, server.Accepted);

        var open = new SsrfGuard(dns, allowLoopbackForTests: true);
        using var h2 = PinnedConnectCallback.CreateHandler(open);
        using var c2 = new HttpClient(h2, disposeHandler: false);
        Assert.Equal(HttpStatusCode.OK, (await c2.GetAsync($"http://interno.example:{server.Port}/")).StatusCode);
    }

    private sealed class RawHttpServer : IDisposable
    {
        private readonly TcpListener _l = new(IPAddress.Loopback, 0);
        private readonly CancellationTokenSource _cts = new();
        private int _accepted;
        public int Accepted => Volatile.Read(ref _accepted);
        public int Port => ((IPEndPoint)_l.LocalEndpoint).Port;

        public RawHttpServer()
        {
            _l.Start();
            _ = Task.Run(async () =>
            {
                try
                {
                    while (true)
                    {
                        var c = await _l.AcceptTcpClientAsync(_cts.Token);
                        Interlocked.Increment(ref _accepted);
                        _ = Task.Run(async () =>
                        {
                            using var _ = c;
                            var s = c.GetStream();
                            var buf = new byte[4096];
                            await s.ReadAtLeastAsync(buf, 1);
                            await s.WriteAsync(Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Length: 4\r\nConnection: close\r\n\r\nhola"));
                        });
                    }
                }
                catch { }
            });
        }

        public void Dispose() { _cts.Cancel(); _l.Stop(); }
    }

    // ---------- 5. IpRangeGuard ----------

    [Theory]
    [InlineData("::7f00:1")]
    [InlineData("2002:0a00:0001::1")]
    [InlineData("2001:db8::1")]
    [InlineData("64:ff9b:1::a00:1")]
    [InlineData("100::1")]
    [InlineData("192.88.99.1")]
    [InlineData("2001::1")]
    public void Special_ranges_are_blocked(string ip) => Assert.True(IpRangeGuard.IsBlocked(IPAddress.Parse(ip)));

    [Fact]
    public void Public_6to4_address_is_allowed() => Assert.False(IpRangeGuard.IsBlocked(IPAddress.Parse("2002:0808:0808::1")));

    // ---------- 6. error_inesperado y requests.jsonl ----------

    private static StubHandler Site(string html, Func<HttpRequestMessage, HttpResponseMessage?>? docs = null, string robots = "User-agent: *\nDisallow:\n") =>
        new(r =>
        {
            var p = r.RequestUri!.AbsolutePath;
            if (p == "/robots.txt") return TestKit.Text(robots, type: "text/plain");
            if (p == "/pagina/") return TestKit.Text(html);
            if (docs?.Invoke(r) is { } d) return d;
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([1]) { Headers = { { "Content-Type", "application/pdf" } } } };
        });

    [Fact]
    public async Task Unexpected_exception_on_a_link_is_recorded_and_batch_continues()
    {
        var h = Site("<a href='/d/boom.pdf'>boom</a><a href='/d/ok.pdf'>ok</a>",
            r => r.RequestUri!.AbsolutePath == "/d/boom.pdf" ? throw new InvalidOperationException("fallo inesperado") : null);
        var (f, _) = TestKit.Fetcher(h);
        var res = await new InventoryRunner(TestKit.Options(), f, Clock).RunAsync(default);
        Assert.Equal(2, res.Records.Count);
        Assert.Equal("error_inesperado", res.Records[0].Error);
        Assert.Equal("/d/boom.pdf", res.Records[0].LinkUrl);
        Assert.Null(res.Records[1].Error);
        Assert.Equal(200, res.Records[1].HttpStatus);
    }

    [Fact]
    public async Task Abort_after_requests_leaves_log_that_is_written_to_requests_jsonl()
    {
        var h = new StubHandler(r => r.RequestUri!.AbsolutePath == "/robots.txt"
            ? TestKit.Text("User-agent: *\nDisallow:\n", type: "text/plain")
            : TestKit.Text("error", HttpStatusCode.InternalServerError));
        var (f, _) = TestKit.Fetcher(h);
        var ex = await Assert.ThrowsAsync<InventoryAbortException>(() => new InventoryRunner(TestKit.Options(), f, Clock).RunAsync(default));
        Assert.Equal("http_error", ex.Code);
        Assert.Equal(2, f.Log.Count);

        var dir = Path.Combine(Path.GetTempPath(), "imp-" + Guid.NewGuid().ToString("N"));
        try
        {
            ManifestWriter.WriteRequestLog(dir, f.Log);
            var lines = File.ReadAllLines(Path.Combine(dir, "requests.jsonl"));
            Assert.Equal(2, lines.Length);
            Assert.Contains("/robots.txt", lines[0]);
            Assert.Contains("\"status\":500", lines[1]);
            Assert.Equal(["requests.jsonl"], Directory.GetFiles(dir).Select(p => Path.GetFileName(p)!).ToArray());
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    // ---------- 7. Redirección hacia ruta Disallow ----------

    [Fact]
    public async Task Redirect_to_disallowed_path_is_robots_denegado_and_target_not_requested()
    {
        var h = Site("<a href='/d/a.pdf'>a</a>",
            r => r.RequestUri!.AbsolutePath == "/d/a.pdf" ? TestKit.Redirect("/privado/a.pdf") : null,
            "User-agent: *\nDisallow: /privado/\n");
        var (f, _) = TestKit.Fetcher(h);
        var res = await new InventoryRunner(TestKit.Options(), f, Clock).RunAsync(default);
        Assert.Equal("robots_denegado", res.Records[0].Error);
        Assert.DoesNotContain(h.Requests, q => q.Url.Contains("/privado/"));
    }

    // ---------- 8. Crawl-delay ----------

    [Theory]
    [InlineData("1e300")]
    [InlineData("99999")]
    [InlineData("1e999")]
    [InlineData("61")]
    public async Task Excessive_crawl_delay_aborts_with_controlled_code(string value)
    {
        var robots = $"User-agent: *\nCrawl-delay: {value}\n";
        Assert.Equal("crawl_delay_excesivo", Assert.Throws<InventoryAbortException>(() => RobotsPolicy.Parse(robots).GetCrawlDelay(UA)).Code);

        var h = Site("<a href='/d/a.pdf'>a</a>", robots: robots);
        var (f, _) = TestKit.Fetcher(h);
        var ex = await Assert.ThrowsAsync<InventoryAbortException>(() => new InventoryRunner(TestKit.Options(), f, Clock).RunAsync(default));
        Assert.Equal("crawl_delay_excesivo", ex.Code);
        Assert.Single(h.Requests); // solo robots.txt
    }

    [Fact]
    public void Crawl_delay_at_limit_is_accepted() =>
        Assert.Equal(TimeSpan.FromSeconds(60), RobotsPolicy.Parse("User-agent: *\nCrawl-delay: 60\n").GetCrawlDelay(UA));

    // ---------- 11. robots: grupo con Allow no oculta el wildcard ----------

    [Theory]
    [InlineData("TransparenciaPuertoAdela-Inventario/0.1 (+contacto: PENDIENTE)")]
    [InlineData("abc/1.0")]
    public void Group_for_other_agent_a_does_not_apply_wildcard_disallow_wins(string ua)
    {
        var r = RobotsPolicy.Parse("User-agent: a\nAllow: /\n\nUser-agent: *\nDisallow: /\n");
        Assert.False(r.IsAllowed(ua, "/x.pdf"));
        Assert.True(r.IsAllowed("a/1.0", "/x.pdf"));
    }

    // ---------- 12. ManifestWriter no sobreescribe ----------

    [Fact]
    public void WriteAll_does_not_overwrite_existing_files()
    {
        var dir = Path.Combine(Path.GetTempPath(), "imp-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var existing = Path.Combine(dir, "manifest.csv");
            File.WriteAllText(existing, "ORIGINAL");
            var result = new InventoryResult([Rec("x")], [], 1, null);
            var ex = Assert.Throws<IOException>(() => ManifestWriter.WriteAll(dir, result));
            Assert.Contains("manifest.csv", ex.Message);
            Assert.Equal("ORIGINAL", File.ReadAllText(existing));
            Assert.False(File.Exists(Path.Combine(dir, "manifest.jsonl")));
            Assert.False(File.Exists(Path.Combine(dir, "requests.jsonl")));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public void WriteRequestLog_does_not_overwrite_existing_file()
    {
        var dir = Path.Combine(Path.GetTempPath(), "imp-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var existing = Path.Combine(dir, "requests.jsonl");
            File.WriteAllText(existing, "ORIGINAL");
            var log = new List<RequestLogEntry> { new(DateTimeOffset.UnixEpoch, "GET", "https://example.gov.py/", 200, 1, null) };
            Assert.Throws<IOException>(() => ManifestWriter.WriteRequestLog(dir, log));
            Assert.Equal("ORIGINAL", File.ReadAllText(existing));
        }
        finally { Directory.Delete(dir, true); }
    }
}
