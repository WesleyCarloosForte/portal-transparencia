using System.Globalization;
using System.Text.RegularExpressions;

namespace TransparenciaPuertoAdela.Importer;

public sealed class RobotsPolicy
{
    private sealed record Rule(bool Allow, string Pattern);
    private sealed class Group
    {
        public List<string> Agents { get; } = [];
        public List<Rule> Rules { get; } = [];
        public double? CrawlDelay { get; set; }
    }

    public const int MaxRulesPerGroup = 500;
    private readonly List<Group> _groups;
    private RobotsPolicy(List<Group> groups) => _groups = groups;

    public static RobotsPolicy Parse(string text)
    {
        text = text.TrimStart('\uFEFF');
        var groups = new List<Group>();
        Group? current = null;
        var lastWasAgent = false;
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Split('#')[0].Trim();
            var idx = line.IndexOf(':');
            if (idx <= 0) continue;
            var key = line[..idx].Trim().ToLowerInvariant();
            var value = line[(idx + 1)..].Trim();
            switch (key)
            {
                case "user-agent":
                    if (!lastWasAgent || current is null) { current = new Group(); groups.Add(current); }
                    current.Agents.Add(value.ToLowerInvariant());
                    lastWasAgent = true;
                    continue;
                case "allow" or "disallow":
                    if (current is not null && value.Length > 0)
                    {
                        if (current.Rules.Count >= MaxRulesPerGroup)
                            throw new InventoryAbortException("robots_demasiado_grande", $"robots.txt excede {MaxRulesPerGroup} reglas en un grupo.");
                        current.Rules.Add(new Rule(key == "allow", value));
                    }
                    break;
                case "crawl-delay":
                    if (current is not null && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) && d >= 0)
                        current.CrawlDelay = d;
                    break;
            }
            lastWasAgent = false;
        }
        return new RobotsPolicy(groups);
    }

    private Group? Select(string userAgent)
    {
        // Product token: texto del User-Agent antes de '/' (o de un espacio), comparado por igualdad.
        var token = userAgent.Trim().Split('/', ' ')[0].ToLowerInvariant();
        var specific = _groups.FirstOrDefault(g => token.Length > 0 && g.Agents.Any(a => a != "*" && a == token));
        return specific ?? _groups.FirstOrDefault(g => g.Agents.Contains("*"));
    }

    public const double MaxCrawlDelaySeconds = 60;

    /// <exception cref="InventoryAbortException">crawl_delay_excesivo si supera 60 s o no es representable.</exception>
    public TimeSpan? GetCrawlDelay(string userAgent)
    {
        if (Select(userAgent)?.CrawlDelay is not { } s) return null;
        if (double.IsNaN(s) || double.IsInfinity(s) || s > MaxCrawlDelaySeconds)
            throw new InventoryAbortException("crawl_delay_excesivo", $"Crawl-delay {s.ToString(CultureInfo.InvariantCulture)} s excede el máximo de {MaxCrawlDelaySeconds} s.");
        return TimeSpan.FromSeconds(s);
    }

    /// <summary>Regla de mayor longitud gana; empate favorece Allow.</summary>
    public bool IsAllowed(string userAgent, string pathAndQuery)
    {
        var g = Select(userAgent);
        if (g is null) return true;
        Rule? best = null;
        foreach (var r in g.Rules)
        {
            if (!Matches(r.Pattern, pathAndQuery, onTimeout: !r.Allow)) continue;
            if (best is null || r.Pattern.Length > best.Pattern.Length
                || (r.Pattern.Length == best.Pattern.Length && r.Allow && !best.Allow)) best = r;
        }
        return best?.Allow ?? true;
    }

    private static bool Matches(string pattern, string path, bool onTimeout)
    {
        var anchored = pattern.EndsWith('$');
        if (anchored) pattern = pattern[..^1];
        var rx = "^" + string.Join(".*", pattern.Split('*').Select(Regex.Escape)) + (anchored ? "$" : string.Empty);
        try { return Regex.IsMatch(path, rx, RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100)); }
        catch (RegexMatchTimeoutException) { return onTimeout; } // conservador: un Disallow que no se puede evaluar se aplica; un Allow no
    }
}
