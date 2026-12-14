using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace TransparenciaPuertoAdela.Importer;

/// <summary>
/// Ubica un archivo (a/href, img/src, srcset, data-src) en el HTML de una página y extrae texto del enlace,
/// alt, último encabezado previo y fecha visible (&lt;time datetime&gt; previo o meta article:published_time
/// solo en páginas de entrada /AAAA/MM/DD/). No ejecuta scripts ni infiere datos.
/// </summary>
public static partial class PageMetadataExtractor
{
    [GeneratedRegex(@"<!--.*?-->|<script\b.*?</script\s*>|<style\b.*?</style\s*>", RegexOptions.Singleline | RegexOptions.IgnoreCase)]
    private static partial Regex Noise();
    [GeneratedRegex(@"<(/?)([a-zA-Z][a-zA-Z0-9]*)((?:""[^""]*""|'[^']*'|[^>""'])*)>", RegexOptions.Singleline)]
    private static partial Regex Tag();
    [GeneratedRegex(@"([a-zA-Z_:][-a-zA-Z0-9_:.]*)\s*=\s*(?:""([^""]*)""|'([^']*)'|([^\s""'>]+))", RegexOptions.Singleline)]
    private static partial Regex Attr();
    [GeneratedRegex(@"-\d+x\d+(?=\.[A-Za-z0-9]+$)|-scaled(?=\.[A-Za-z0-9]+$)")]
    private static partial Regex SizeSuffix();
    [GeneratedRegex(@"^/\d{4}/\d{2}/\d{2}/")]
    private static partial Regex PostPath();

    public static List<PageMatch> Extract(string html, Uri pageUrl, string fileUrl)
    {
        var result = new List<PageMatch>();
        if (!Uri.TryCreate(fileUrl, UriKind.Absolute, out var fileUri)) return result;
        var target = UrlCrossCheck.Key(fileUrl);
        var targetBase = BaseKey(fileUri);
        html = Noise().Replace(html, " ");
        var isPost = PostPath().IsMatch(pageUrl.AbsolutePath);

        string? metaDate = null;
        string? heading = null, time = null;
        var buf = new StringBuilder();
        var inHeading = false;
        string? anchorHref = null; var anchorText = new StringBuilder(); string? anchorMatch = null; string? anchorAlt = null;
        var last = 0;

        string? Match(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw) || !Uri.TryCreate(pageUrl, WebUtility.HtmlDecode(raw.Trim()), out var abs)) return null;
            if (abs.Scheme is not ("http" or "https")) return null;
            if (UrlCrossCheck.Key(abs.AbsoluteUri) == target) return "exacto";
            return BaseKey(abs) == targetBase ? "variante_de_tamano" : null;
        }
        PageMatch Make(string kind, string? text, string? alt) =>
            new(UrlNormalizer.Redact(pageUrl.AbsoluteUri), kind, Clean(text), Clean(alt), heading, time ?? (isPost ? metaDate : null),
                time is not null ? "time" : isPost && metaDate is not null ? "meta_article_published_time" : null);

        foreach (Match m in Tag().Matches(html))
        {
            var text = html[last..m.Index];
            if (inHeading) buf.Append(text);
            if (anchorHref is not null) anchorText.Append(text);
            last = m.Index + m.Length;

            var closing = m.Groups[1].Value == "/";
            var name = m.Groups[2].Value.ToLowerInvariant();
            if (closing)
            {
                if (name.Length == 2 && name[0] == 'h' && char.IsDigit(name[1]) && inHeading)
                { inHeading = false; heading = Clean(buf.ToString()) ?? heading; }
                else if (name == "a" && anchorHref is not null)
                {
                    if (anchorMatch is not null) result.Add(Make(anchorMatch, anchorText.ToString(), anchorAlt));
                    anchorHref = null; anchorMatch = null; anchorAlt = null; anchorText.Clear();
                }
                continue;
            }
            var attrs = ParseAttrs(m.Groups[3].Value);
            if (name == "article") { heading = null; time = null; }
            else if (name.Length == 2 && name[0] == 'h' && char.IsDigit(name[1])) { inHeading = true; buf.Clear(); }
            else if (name == "time" && attrs.TryGetValue("datetime", out var dt) && !string.IsNullOrWhiteSpace(dt)) time = WebUtility.HtmlDecode(dt.Trim());
            else if (name == "meta" && attrs.TryGetValue("property", out var prop) && prop == "article:published_time" && attrs.TryGetValue("content", out var c))
                metaDate ??= WebUtility.HtmlDecode(c.Trim());
            else if (name == "a")
            {
                attrs.TryGetValue("href", out var href);
                anchorHref = href ?? ""; anchorText.Clear(); anchorAlt = null;
                anchorMatch = Match(href);
            }
            else if (name == "img")
            {
                attrs.TryGetValue("alt", out var alt);
                string? kind = null;
                foreach (var key in new[] { "src", "data-src", "data-lazy-src" })
                    if (attrs.TryGetValue(key, out var v)) kind ??= Match(v);
                if (kind is null && attrs.TryGetValue("srcset", out var ss))
                    foreach (var part in ss.Split(',')) kind ??= Match(part.Trim().Split(' ')[0]);
                if (kind is not null)
                {
                    if (anchorHref is not null) { anchorAlt = alt; anchorMatch ??= kind; }
                    else result.Add(Make(kind, null, alt));
                }
                else if (anchorHref is not null) anchorAlt = alt;
            }
        }
        return result;
    }

    private static Dictionary<string, string> ParseAttrs(string s)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match m in Attr().Matches(s))
            d.TryAdd(m.Groups[1].Value, m.Groups[2].Success ? m.Groups[2].Value : m.Groups[3].Success ? m.Groups[3].Value : m.Groups[4].Value);
        return d;
    }

    private static string BaseKey(Uri u)
    {
        var k = UrlCrossCheck.Key(u.AbsoluteUri);
        var q = k.IndexOf('?'); if (q >= 0) k = k[..q];
        return SizeSuffix().Replace(k, "");
    }

    internal static string? Clean(string? s)
    {
        if (s is null) return null;
        var t = Regex.Replace(WebUtility.HtmlDecode(Regex.Replace(s, "<[^>]*>", " ")), @"\s+", " ").Trim();
        return t.Length == 0 ? null : t.Length > 300 ? t[..300] : t;
    }
}
