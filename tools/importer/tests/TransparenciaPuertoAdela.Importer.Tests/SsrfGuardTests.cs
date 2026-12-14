using System.Net;

namespace TransparenciaPuertoAdela.Importer.Tests;

public class SsrfGuardTests
{
    [Fact]
    public async Task Host_resolving_to_private_ip_is_blocked()
    {
        var dns = new FakeDnsResolver();
        dns.Map["a.test"] = [IPAddress.Parse("10.1.2.3")];
        var ex = await Assert.ThrowsAsync<FetchException>(() => new SsrfGuard(dns).ResolveAndValidateAsync("a.test", default));
        Assert.Equal("ssrf_bloqueado", ex.Code);
    }

    [Fact]
    public async Task Any_private_address_among_many_blocks()
    {
        var dns = new FakeDnsResolver();
        dns.Map["a.test"] = [TestKit.PublicIp, IPAddress.Parse("192.168.0.9")];
        await Assert.ThrowsAsync<FetchException>(() => new SsrfGuard(dns).ResolveAndValidateAsync("a.test", default));
    }

    [Fact]
    public async Task Public_resolution_passes()
    {
        var ips = await new SsrfGuard(TestKit.Dns("a.test")).ResolveAndValidateAsync("a.test", default);
        Assert.Single(ips);
    }

    [Fact]
    public async Task Dns_failure_is_dns_error()
    {
        var ex = await Assert.ThrowsAsync<FetchException>(() => new SsrfGuard(new FakeDnsResolver()).ResolveAndValidateAsync("nx.test", default));
        Assert.Equal("dns_error", ex.Code);
    }
}
