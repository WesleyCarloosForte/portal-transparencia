using System.Globalization;

namespace TransparenciaPuertoAdela.Importer;

public static class CliParser
{
    public const string DefaultUserAgent = "TransparenciaPuertoAdela-Inventario/0.1 (+contacto: PENDIENTE)";
    public const int MinDelayMs = 2000;

    public static CliParseResult Parse(string[] args, Func<DateTime>? utcNow = null)
    {
        if (args.Length == 0 || args[0] != "inventory") return Fail("Comando requerido: inventory");
        string? seed = null, userAgent = null, outDir = null;
        var hosts = new List<string>();
        var allowWww = false; var dry = false;
        var delay = MinDelayMs; var timeout = 15; long max = 5 * 1024 * 1024;

        for (var i = 1; i < args.Length; i++)
        {
            string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"Falta valor para {args[i]}");
            try
            {
                switch (args[i])
                {
                    case "--seed": seed = Next(); break;
                    case "--allow-host": hosts.Add(Next()); break;
                    case "--allow-www": allowWww = true; break;
                    case "--out": outDir = Next(); break;
                    case "--delay-ms": delay = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                    case "--timeout-s": timeout = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                    case "--max-bytes": max = long.Parse(Next(), CultureInfo.InvariantCulture); break;
                    case "--user-agent": userAgent = Next(); break;
                    case "--dry-run": dry = true; break;
                    default: return Fail($"Opción desconocida: {args[i]}");
                }
            }
            catch (Exception ex) when (ex is ArgumentException or FormatException or OverflowException)
            {
                return Fail(ex.Message);
            }
        }
        if (seed is null) return Fail("--seed es obligatorio");
        if (!Uri.TryCreate(seed, UriKind.Absolute, out var u) || (u.Scheme != "http" && u.Scheme != "https"))
            return Fail("--seed debe ser una URL http/https absoluta");
        if (hosts.Count == 0) return Fail("--allow-host es obligatorio");
        if (!new HostAllowlist(hosts, allowWww).IsAllowed(u.IdnHost)) return Fail("El host de --seed no está en --allow-host");
        if (delay < MinDelayMs) return Fail($"--delay-ms mínimo {MinDelayMs} (el plan solo permite aumentarlo)");
        if (timeout <= 0) return Fail("--timeout-s debe ser > 0");
        if (max <= 0) return Fail("--max-bytes debe ser > 0");
        outDir ??= Path.Combine("inventory-out", (utcNow?.Invoke() ?? DateTime.UtcNow).ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture));
        return new CliParseResult(new CliOptions(seed, hosts, allowWww, outDir, delay, timeout, max, userAgent ?? DefaultUserAgent, dry), null);
    }

    private static CliParseResult Fail(string e) => new(null, e);
}
