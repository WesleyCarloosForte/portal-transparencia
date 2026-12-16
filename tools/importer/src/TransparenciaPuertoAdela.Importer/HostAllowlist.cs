namespace TransparenciaPuertoAdela.Importer;

public sealed class HostAllowlist
{
    private readonly HashSet<string> _hosts;
    private readonly bool _allowWww;

    public HostAllowlist(IEnumerable<string> hosts, bool allowWww = false)
    {
        _hosts = hosts.Select(Canon).Where(h => h.Length > 0).ToHashSet(StringComparer.Ordinal);
        _allowWww = allowWww;
    }

    public bool IsAllowed(string host)
    {
        var h = Canon(host);
        if (h.Length == 0) return false;
        if (_hosts.Contains(h)) return true;
        if (!_allowWww) return false;
        return h.StartsWith("www.", StringComparison.Ordinal)
            ? _hosts.Contains(h[4..])
            : _hosts.Contains("www." + h);
    }

    private static string Canon(string host) => host.Trim().TrimEnd('.').ToLowerInvariant();
}
