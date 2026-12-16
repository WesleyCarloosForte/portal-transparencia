namespace TransparenciaPuertoAdela.Importer;

public static class UrlNormalizer
{
    /// <summary>Esquema/host en minúsculas, sin fragmento y sin puerto por defecto.</summary>
    public static string Normalize(Uri uri)
    {
        var b = new UriBuilder(uri) { Fragment = string.Empty };
        return Redact(b.Uri.GetComponents(UriComponents.AbsoluteUri & ~UriComponents.Fragment, UriFormat.UriEscaped));
    }

    /// <summary>AbsoluteUri con user:pass enmascarado como ***.</summary>
    public static string Redact(Uri uri) => Redact(uri.AbsoluteUri);

    /// <summary>Enmascara user:pass de cualquier cadena con forma esquema://userinfo@host.</summary>
    public static string Redact(string url) =>
        System.Text.RegularExpressions.Regex.Replace(url, @"^([A-Za-z][A-Za-z0-9+.\-]*://)[^/?#@]*@", "$1***@");
}
