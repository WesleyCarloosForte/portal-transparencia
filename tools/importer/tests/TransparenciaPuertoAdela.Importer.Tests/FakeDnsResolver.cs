using System.Net;

namespace TransparenciaPuertoAdela.Importer.Tests;

public sealed class FakeDnsResolver : IDnsResolver
{
    public Dictionary<string, IPAddress[]> Map { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Task<IPAddress[]> ResolveAsync(string host, CancellationToken ct) =>
        IPAddress.TryParse(host, out var ip) ? Task.FromResult(new[] { ip })
        : Map.TryGetValue(host, out var r) ? Task.FromResult(r)
        : throw new InvalidOperationException("NXDOMAIN " + host);
}
