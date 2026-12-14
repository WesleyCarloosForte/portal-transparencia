using System.Net;

namespace TransparenciaPuertoAdela.Importer;

/// <summary>Parser mínimo de atributos de una etiqueta (contenido entre el nombre y '>').</summary>
public static class HtmlAttributeParser
{
    public static Dictionary<string, string> Parse(string s)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var i = 0;
        while (i < s.Length)
        {
            while (i < s.Length && (char.IsWhiteSpace(s[i]) || s[i] == '/')) i++;
            var start = i;
            while (i < s.Length && !char.IsWhiteSpace(s[i]) && s[i] != '=' && s[i] != '/') i++;
            if (i == start) { i++; continue; }
            var name = s[start..i];
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
            var value = string.Empty;
            if (i < s.Length && s[i] == '=')
            {
                i++;
                while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
                if (i < s.Length && (s[i] == '"' || s[i] == '\''))
                {
                    var q = s[i++];
                    var vs = i;
                    while (i < s.Length && s[i] != q) i++;
                    value = s[vs..i];
                    if (i < s.Length) i++;
                }
                else
                {
                    var vs = i;
                    while (i < s.Length && !char.IsWhiteSpace(s[i])) i++;
                    value = s[vs..i];
                }
            }
            d.TryAdd(name, WebUtility.HtmlDecode(value));
        }
        return d;
    }
}
