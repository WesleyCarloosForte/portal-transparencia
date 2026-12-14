using System.Net;

namespace TransparenciaPuertoAdela.Importer;

public sealed class SsrfGuard(IDnsResolver resolver, bool allowLoopbackForTests = false)
{
    public void ValidateLiteral(IPAddress ip)
    {
        if (IpRangeGuard.IsBlocked(ip, allowLoopbackForTests))
            throw new FetchException("ssrf_bloqueado", $"IP no permitida: {ip}");
    }

    /// <summary>Resuelve el host y exige que TODAS las IP sean públicas.</summary>
    public async Task<IPAddress[]> ResolveAndValidateAsync(string host, CancellationToken ct)
    {
        IPAddress[] ips;
        try { ips = await resolver.ResolveAsync(host, ct).WaitAsync(ct); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new FetchException("dns_error", $"No se pudo resolver {host}");
        }
        if (ips.Length == 0) throw new FetchException("dns_error", $"Sin direcciones para {host}");
        foreach (var ip in ips) ValidateLiteral(ip);
        return ips;
    }
}
