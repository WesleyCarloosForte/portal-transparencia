using System.Text.RegularExpressions;

namespace TransparenciaPuertoAdela.Importer;

/// <summary>Filtra miniaturas autogeneradas de WordPress y activos técnicos de plugins.</summary>
public static partial class WpAssetFilter
{
    private const int RegexTimeoutMs = 100;

    [GeneratedRegex(@"-\d+x\d+(?=\.[^./]+$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, RegexTimeoutMs)]
    private static partial Regex ThumbnailPattern();

    public static bool ShouldOmit(string? ruta, string? url) =>
        IsThumbnail(ruta) || IsThumbnail(url) || IsPluginAsset(url) || IsPluginAsset(ruta);

    public static bool IsThumbnail(string? pathOrUrl) =>
        !string.IsNullOrWhiteSpace(pathOrUrl) && ThumbnailPattern().IsMatch(pathOrUrl.Trim());

    public static bool IsPluginAsset(string? pathOrUrl) =>
        !string.IsNullOrWhiteSpace(pathOrUrl) &&
        pathOrUrl.Contains("/wp-content/plugins/", StringComparison.OrdinalIgnoreCase);
}
