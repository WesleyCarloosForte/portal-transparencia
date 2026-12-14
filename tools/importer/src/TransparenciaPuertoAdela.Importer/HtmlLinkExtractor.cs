using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace TransparenciaPuertoAdela.Importer;

/// <summary>Extrae enlaces &lt;a href&gt; con su texto y el último h1-h4 previo. No ejecuta scripts.</summary>
public static class HtmlLinkExtractor
{
    public static List<ExtractedLink> Extract(string html)
    {
        var links = new List<ExtractedLink>();
        string? context = null;
        var i = 0;
        string? openHref = null;
        var anchorText = new StringBuilder();
        var headingText = new StringBuilder();
        var inHeading = false;

        while (i < html.Length)
        {
            var lt = html.IndexOf('<', i);
            if (lt < 0) { AppendText(html[i..]); break; }
            if (lt > i) AppendText(html[i..lt]);

            if (string.CompareOrdinal(html, lt, "<!--", 0, 4) == 0)
            {
                var end = html.IndexOf("-->", lt + 4, StringComparison.Ordinal);
                i = end < 0 ? html.Length : end + 3;
                continue;
            }
            var gt = FindTagEnd(html, lt);
            if (gt < 0) break;
            var inner = html[(lt + 1)..gt];
            i = gt + 1;
            if (inner.Length == 0 || inner[0] == '!' || inner[0] == '?') continue;

            var closing = inner[0] == '/';
            var body = closing ? inner[1..] : inner;
            var nameEnd = 0;
            while (nameEnd < body.Length && !char.IsWhiteSpace(body[nameEnd]) && body[nameEnd] != '/') nameEnd++;
            var name = body[..nameEnd].ToLowerInvariant();

            if (!closing && (name == "script" || name == "style"))
            {
                var m = Regex.Match(html[i..], "</" + name + @"\s*>", RegexOptions.IgnoreCase);
                i = m.Success ? i + m.Index + m.Length : html.Length;
                continue;
            }
            if (name is "h1" or "h2" or "h3" or "h4")
            {
                if (!closing) { inHeading = true; headingText.Clear(); }
                else if (inHeading)
                {
                    inHeading = false;
                    var t = Normalize(headingText.ToString());
                    if (t is not null) context = t;
                }
            }
            else if (name == "a")
            {
                if (!closing)
                {
                    FlushAnchor();
                    var attrs = HtmlAttributeParser.Parse(body[nameEnd..]);
                    if (attrs.TryGetValue("href", out var href) && !string.IsNullOrWhiteSpace(href))
                    {
                        openHref = href.Trim();
                        anchorText.Clear();
                    }
                }
                else FlushAnchor();
            }
        }
        FlushAnchor();
        return links;

        void AppendText(string raw)
        {
            var t = WebUtility.HtmlDecode(raw);
            if (openHref is not null) anchorText.Append(t);
            if (inHeading) headingText.Append(t);
        }
        void FlushAnchor()
        {
            if (openHref is null) return;
            links.Add(new ExtractedLink(openHref, Normalize(anchorText.ToString()), context));
            openHref = null;
        }
    }

    private static int FindTagEnd(string s, int start)
    {
        char? quote = null;
        for (var k = start + 1; k < s.Length; k++)
        {
            var c = s[k];
            if (quote is not null) { if (c == quote) quote = null; }
            else if (c == '"' || c == '\'') quote = c;
            else if (c == '>') return k;
        }
        return -1;
    }

    private static string? Normalize(string s)
    {
        var t = Regex.Replace(s.Replace(' ', ' '), @"\s+", " ").Trim();
        return t.Length == 0 ? null : t;
    }
}
