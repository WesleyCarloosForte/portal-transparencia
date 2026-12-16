using System.Net;
using System.Text;

namespace TransparenciaPuertoAdela.Importer.Tests;

/// <summary>Pruebas de la segunda ronda de hallazgos del importador (OR1-QA2).</summary>
public class SecurityRound2Tests
{
    private static readonly FixedTimeProvider Clock = new(new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero));
    private const string UA = "UA-Test/1.0";

    private sealed class ThrowingReadStream : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new IOException("conexión reiniciada");
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default) => throw new IOException("conexión reiniciada");
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct) => throw new IOException("conexión reiniciada");
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    private static HttpResponseMessage Broken() => new(HttpStatusCode.OK) { Content = new StreamContent(new ThrowingReadStream()) };

    private static string Tmp() => Path.Combine(Path.GetTempPath(), "imp-" + Guid.NewGuid().ToString("N"));

    // ---------- robots.txt con BOM ----------

    [Fact]
    public async Task Robots_with_utf8_bom_still_disallows()
    {
        var bom = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(Encoding.ASCII.GetBytes("User-agent: *\nDisallow: /")).ToArray();
        var h = new StubHandler(r => r.RequestUri!.AbsolutePath == "/robots.txt"
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bom) }
            : TestKit.Text("<a href='/d/a.pdf'>a</a>"));
        var (f, _) = TestKit.Fetcher(h);
        var ex = await Assert.ThrowsAsync<InventoryAbortException>(() => new InventoryRunner(TestKit.Options(), f, Clock).RunAsync(default));
        Assert.Equal("robots_denegado", ex.Code);
        Assert.Single(h.Requests); // solo robots.txt
    }

    [Fact]
    public void Robots_parse_with_bom_char_is_not_allowed()
    {
        var text = Encoding.UTF8.GetString(new byte[] { 0xEF, 0xBB, 0xBF }.Concat(Encoding.ASCII.GetBytes("User-agent: *\nDisallow: /")).ToArray());
        Assert.False(RobotsPolicy.Parse(text).IsAllowed(UA, "/pagina/"));
    }

    // ---------- IOException durante el cuerpo ----------

    [Fact]
    public async Task Io_error_reading_robots_body_aborts_inventory_not_raw_ioexception()
    {
        var h = new StubHandler(_ => Broken());
        var (f, _) = TestKit.Fetcher(h);
        var ex = await Assert.ThrowsAsync<InventoryAbortException>(() => new InventoryRunner(TestKit.Options(), f, Clock).RunAsync(default));
        Assert.Equal("robots_no_disponible", ex.Code);
        Assert.Equal("error_de_red", f.Log[0].Error);
    }

    [Fact]
    public async Task Io_error_reading_seed_body_aborts_inventory_not_raw_ioexception()
    {
        var h = new StubHandler(r => r.RequestUri!.AbsolutePath == "/robots.txt"
            ? TestKit.Text("User-agent: *\nDisallow:\n", type: "text/plain") : Broken());
        var (f, _) = TestKit.Fetcher(h);
        var ex = await Assert.ThrowsAsync<InventoryAbortException>(() => new InventoryRunner(TestKit.Options(), f, Clock).RunAsync(default));
        Assert.Equal("semilla_no_disponible", ex.Code);
    }

    [Fact]
    public async Task Io_error_on_a_link_is_recorded_as_error_de_red_and_logged()
    {
        var h = new StubHandler(r =>
        {
            var p = r.RequestUri!.AbsolutePath;
            if (p == "/robots.txt") return TestKit.Text("User-agent: *\nDisallow:\n", type: "text/plain");
            if (p == "/pagina/") return TestKit.Text("<a href='/d/rota.pdf'>r</a><a href='/d/ok.pdf'>ok</a>");
            if (p == "/d/rota.pdf") throw new IOException("reset por el par");
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent([1]) { Headers = { { "Content-Type", "application/pdf" } } } };
        });
        var (f, _) = TestKit.Fetcher(h);
        var res = await new InventoryRunner(TestKit.Options(), f, Clock).RunAsync(default);
        Assert.Equal("error_de_red", res.Records[0].Error);
        Assert.Null(res.Records[1].Error);
        Assert.Contains(f.Log, e => e.Url.EndsWith("/d/rota.pdf") && e.Error == "error_de_red");
    }

    // ---------- DNS que ignora el token ----------

    private sealed class HangingDns : IDnsResolver
    {
        public Task<IPAddress[]> ResolveAsync(string host, CancellationToken ct) => new TaskCompletionSource<IPAddress[]>().Task;
    }

    [Fact]
    public async Task Dns_resolver_ignoring_token_times_out_within_twice_the_timeout()
    {
        var timeout = TimeSpan.FromSeconds(1);
        var delay = new RecordingDelayProvider();
        var f = new SafeFetcher(new HttpClient(new StubHandler(_ => TestKit.Text("x"))), new SsrfGuard(new HangingDns()),
            new HostAllowlist(["example.gov.py"], false), delay,
            new FetcherSettings(TimeSpan.FromSeconds(2), timeout, 1000, UA, 5));
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var ex = await Assert.ThrowsAsync<FetchException>(() => f.FetchAsync(new Uri("https://example.gov.py/a.pdf"), HttpMethod.Get, true, default));
        sw.Stop();
        Assert.Equal("timeout", ex.Code);
        Assert.True(sw.Elapsed < timeout * 2, $"tardó {sw.Elapsed}");
    }

    // ---------- Fallback a la segunda IP ----------

    [Fact]
    public async Task Connect_falls_back_to_second_ip_when_first_refuses()
    {
        var listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            _ = Task.Run(async () =>
            {
                using var c = await listener.AcceptTcpClientAsync();
                var s = c.GetStream();
                var buf = new byte[4096];
                _ = await s.ReadAsync(buf);
                await s.WriteAsync(Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Length: 4\r\nConnection: close\r\n\r\nhola"));
            });
            var dns = new FakeDnsResolver();
            dns.Map["dual.example"] = [IPAddress.Parse("127.0.0.2"), IPAddress.Parse("127.0.0.1")];
            using var handler = PinnedConnectCallback.CreateHandler(new SsrfGuard(dns, allowLoopbackForTests: true));
            using var http = new HttpClient(handler, disposeHandler: false);
            var resp = await http.GetAsync($"http://dual.example:{port}/");
            Assert.Equal("hola", await resp.Content.ReadAsStringAsync());
        }
        finally { listener.Stop(); }
    }

    // ---------- CSV ----------

    private static ManifestRecord Rec(string text) =>
        new("https://example.gov.py/pagina/", "https://example.gov.py/a.pdf", null, text, null, 200, null, null, null, "2026-12-14T10:00:00Z", null, null);

    [Fact]
    public void Csv_neutralizes_formula_after_leading_spaces()
    {
        var csv = ManifestWriter.ToCsv([Rec("  =1+1")]);
        Assert.Contains("'  =1+1", csv);
        Assert.DoesNotContain(",  =1+1", csv);
    }

    [Fact]
    public void Csv_neutralizes_formula_after_semicolon()
    {
        var csv = ManifestWriter.ToCsv([Rec("a;=1+1")]);
        Assert.Contains("a;'=1+1", csv);
    }

    // ---------- Credenciales en URL ----------

    [Fact]
    public async Task Url_with_credentials_is_rejected_and_secret_never_reaches_outputs()
    {
        var h = new StubHandler(r => r.RequestUri!.AbsolutePath switch
        {
            "/robots.txt" => TestKit.Text("User-agent: *\nDisallow:\n", type: "text/plain"),
            "/pagina/" => TestKit.Text("<a href='https://user:secret@example.gov.py/a.pdf'>a</a>"),
            _ => TestKit.Text("x"),
        });
        var (f, _) = TestKit.Fetcher(h);
        var res = await new InventoryRunner(TestKit.Options(), f, Clock).RunAsync(default);
        Assert.Equal("url_con_credenciales", res.Records[0].Error);
        Assert.DoesNotContain(h.Requests, q => q.Url.Contains("a.pdf"));
        var dir = Tmp();
        try
        {
            ManifestWriter.WriteAll(dir, res);
            foreach (var file in Directory.GetFiles(dir))
                Assert.DoesNotContain("secret", File.ReadAllText(file));
            Assert.Equal(3, Directory.GetFiles(dir).Length);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }

    // ---------- IpRangeGuard ----------

    [Theory]
    [InlineData("::ffff:0:7f00:1")]
    [InlineData("2001:10::1")]
    [InlineData("2001:20::1")]
    [InlineData("3fff::1")]
    [InlineData("5f00::1")]
    public void Newly_reserved_ipv6_ranges_are_blocked(string ip) => Assert.True(IpRangeGuard.IsBlocked(IPAddress.Parse(ip)), ip);

    // ---------- robots: límites ----------

    [Fact]
    public void Robots_with_501_rules_in_one_group_aborts_and_500_is_accepted()
    {
        string Build(int n) => "User-agent: *\n" + string.Concat(Enumerable.Range(0, n).Select(i => $"Disallow: /r{i}/\n"));
        Assert.NotNull(RobotsPolicy.Parse(Build(500)));
        var ex = Assert.Throws<InventoryAbortException>(() => RobotsPolicy.Parse(Build(501)));
        Assert.Equal("robots_demasiado_grande", ex.Code);
    }

    // Patrón con backtracking catastrófico: la evaluación expira (100 ms) sobre una ruta larga que no termina en 'b'.
    private const string Redos = "/*a*a*a*a*a*a*a*a*a*a*a*a*b";
    private static readonly string LongPath = "/" + new string('a', 60) + "c";

    [Fact]
    public void Regex_timeout_on_disallow_counts_as_match_so_path_is_blocked()
    {
        var p = RobotsPolicy.Parse($"User-agent: *\nDisallow: {Redos}\n");
        Assert.False(p.IsAllowed(UA, LongPath));
    }

    [Fact]
    public void Regex_timeout_on_allow_does_not_count_as_match_so_disallow_wins()
    {
        var p = RobotsPolicy.Parse($"User-agent: *\nDisallow: /\nAllow: {Redos}\n");
        Assert.False(p.IsAllowed(UA, LongPath));
    }
}
