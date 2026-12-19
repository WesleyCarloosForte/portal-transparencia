namespace TransparenciaPuertoAdela.Importer.Tests;

public class WpAssetFilterTests
{
    [Theory]
    [InlineData("archivos/aa/foto-250x175.jpg", true)]
    [InlineData("archivos/aa/LOGO-723x1024.JPEG", true)]
    [InlineData("https://x.gov.py/wp-content/uploads/2025/01/img-1024x768.png", true)]
    [InlineData("archivos/aa/foto.jpg", false)]
    [InlineData("archivos/aa/foto-scaled.jpeg", false)]
    [InlineData("archivos/aa/informe-2025x2.pdf", true)]
    [InlineData("archivos/aa/250x175.jpg", false)]
    [InlineData(null, false)]
    [InlineData("", false)]
    public void IsThumbnail_detects_wordpress_size_suffix(string? input, bool expected)
    {
        Assert.Equal(expected, WpAssetFilter.IsThumbnail(input));
    }

    [Theory]
    [InlineData("https://x.gov.py/wp-content/plugins/wpforms-lite/assets/images/submit-spin.svg", true)]
    [InlineData("https://x.gov.py/WP-CONTENT/PLUGINS/otro/icon.png", true)]
    [InlineData("https://x.gov.py/wp-content/uploads/2025/01/acta.pdf", false)]
    [InlineData(null, false)]
    [InlineData("", false)]
    public void IsPluginAsset_detects_wp_content_plugins(string? input, bool expected)
    {
        Assert.Equal(expected, WpAssetFilter.IsPluginAsset(input));
    }

    [Theory]
    [InlineData("archivos/aa/foto-250x175.jpg", "https://x.gov.py/foto-250x175.jpg", true)]
    [InlineData("archivos/bb/submit-spin.svg", "https://x.gov.py/wp-content/plugins/wpforms-lite/assets/images/submit-spin.svg", true)]
    [InlineData("archivos/cc/foto.jpg", "https://x.gov.py/wp-content/uploads/foto.jpg", false)]
    public void ShouldOmit_combines_thumbnail_and_plugin_checks(string? ruta, string? url, bool expected)
    {
        Assert.Equal(expected, WpAssetFilter.ShouldOmit(ruta, url));
    }
}
