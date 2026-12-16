using System.Net;

namespace TransparenciaPuertoAdela.Importer;

public interface IDnsResolver
{
    Task<IPAddress[]> ResolveAsync(string host, CancellationToken ct);
}
