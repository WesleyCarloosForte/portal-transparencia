using TransparenciaPuertoAdela.Domain.Contenidos;

namespace TransparenciaPuertoAdela.UnitTests.Contenidos;

public class ValidadorRedesSocialesTests
{
    [Fact]
    public void Validar_acepta_urls_oficiales_https_y_posts_o_reels()
    {
        var errores = ValidadorRedesSociales.Validar(
            "https://www.facebook.com/muni.puertoadela",
            "https://instagram.com/muni.puertoadela",
            ["https://www.instagram.com/p/ABC123/", "https://instagram.com/reel/XYZ789/"]);

        Assert.Empty(errores);
    }

    [Fact]
    public void Validar_acepta_valores_vacios()
    {
        var errores = ValidadorRedesSociales.Validar(null, "", []);
        Assert.Empty(errores);
    }

    [Theory]
    [InlineData("http://www.facebook.com/muni")]
    [InlineData("javascript:alert(1)")]
    [InlineData("https://evil.example/facebook")]
    public void Validar_rechaza_facebook_invalido(string fb)
    {
        var errores = ValidadorRedesSociales.Validar(fb, null, null);
        Assert.True(errores.ContainsKey("facebookUrl"));
    }

    [Theory]
    [InlineData("http://www.instagram.com/muni")]
    [InlineData("https://evil.example/ig")]
    public void Validar_rechaza_instagram_invalido(string ig)
    {
        var errores = ValidadorRedesSociales.Validar(null, ig, null);
        Assert.True(errores.ContainsKey("instagramUrl"));
    }

    [Fact]
    public void Validar_rechaza_post_instagram_sin_p_o_reel_y_mas_de_6()
    {
        var erroresRuta = ValidadorRedesSociales.Validar(null, null, ["https://www.instagram.com/stories/abc/"]);
        Assert.True(erroresRuta.ContainsKey("instagramPostsUrls[0]"));

        var siete = Enumerable.Range(1, 7).Select(i => $"https://www.instagram.com/p/P{i}/").ToList();
        var erroresMax = ValidadorRedesSociales.Validar(null, null, siete);
        Assert.True(erroresMax.ContainsKey("instagramPostsUrls"));
    }
}
