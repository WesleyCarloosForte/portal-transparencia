using TransparenciaPuertoAdela.Domain.Archivos.Validacion;

namespace TransparenciaPuertoAdela.UnitTests.Dominio;

public class ValidadorSvgTests
{
    private const string Ns = "http://www.w3.org/2000/svg";

    private static Domain.Comunes.ResultadoDominio<Domain.Archivos.ResultadoValidacionArchivo> Validar(string xml, string nombre = "a.svg")
    {
        using var f = new ArchivoFalso();
        return ValidadorArchivos.Validar(f.Texto(xml), nombre, null, false, null);
    }

    [Fact]
    public void Svg_valido_se_acepta_con_referencias_locales_y_estilo_inocuo()
    {
        var xml = $"<?xml version=\"1.0\"?><svg xmlns=\"{Ns}\" xmlns:xlink=\"http://www.w3.org/1999/xlink\" width=\"10\" height=\"10\">" +
                  "<defs><linearGradient id=\"g\"/></defs><style>.a{fill:#fff}</style>" +
                  "<rect width=\"5\" height=\"5\" fill=\"url(#g)\" style=\"stroke:red\"/><use xlink:href=\"#g\"/></svg>";
        var r = Validar(xml);
        Assert.Equal("svg", r.Valor!.TipoValidado);
        Assert.Equal("image/svg+xml", r.Valor.MimeType);
    }

    [Theory]
    [InlineData("<script>alert(1)</script>")]
    [InlineData("<rect onload=\"x()\" width=\"1\"/>")]
    [InlineData("<rect ONCLICK=\"x()\" width=\"1\"/>")]
    [InlineData("<foreignObject><div/></foreignObject>")]
    [InlineData("<a href=\"https://ejemplo.invalid/\"><rect/></a>")]
    [InlineData("<image href=\"data:image/png;base64,AAAA\"/>")]
    [InlineData("<use xlink:href=\"http://ejemplo.invalid/x.svg#a\" xmlns:xlink=\"http://www.w3.org/1999/xlink\"/>")]
    [InlineData("<a href=\"javascript:alert(1)\"/>")]
    [InlineData("<animate attributeName=\"href\" values=\"javascript:x\"/>")]
    [InlineData("<rect style=\"fill:url(http://ejemplo.invalid/a)\"/>")]
    [InlineData("<style>@import url(http://ejemplo.invalid/a.css);</style>")]
    [InlineData("<style><![CDATA[ .a{background:url('https://ejemplo.invalid/x')} ]]></style>")]
    [InlineData("<iframe src=\"x\"/>")]
    public void Svg_con_contenido_activo_o_referencias_externas_se_rechaza(string interior)
    {
        var xml = $"<svg xmlns=\"{Ns}\" width=\"10\" height=\"10\">{interior}</svg>";
        Assert.Equal(Domain.Comunes.CodigoError.ArchivoInvalido, Validar(xml).Error!.Codigo);
    }

    [Fact]
    public void Svg_con_dtd_o_entidades_o_instrucciones_de_proceso_se_rechaza()
    {
        Assert.False(Validar($"<!DOCTYPE svg [<!ENTITY x \"y\">]><svg xmlns=\"{Ns}\">&x;</svg>").EsOk);
        Assert.False(Validar($"<!DOCTYPE svg SYSTEM \"http://ejemplo.invalid/a.dtd\"><svg xmlns=\"{Ns}\"/>").EsOk);
        Assert.False(Validar($"<!DOCTYPE svg [<!ENTITY xxe SYSTEM \"file:///etc/passwd\">]><svg xmlns=\"{Ns}\">&xxe;</svg>").EsOk);
        Assert.False(Validar($"<?xml-stylesheet href=\"http://ejemplo.invalid/a.css\"?><svg xmlns=\"{Ns}\"/>").EsOk);
    }

    [Fact]
    public void Svg_mal_formado_o_con_raiz_distinta_o_extension_equivocada_se_rechaza()
    {
        Assert.False(Validar($"<svg xmlns=\"{Ns}\"><rect></svg>").EsOk);
        Assert.False(Validar("<html xmlns=\"http://www.w3.org/1999/xhtml\"/>").EsOk);
        Assert.False(Validar("<svg width=\"1\"/>").EsOk); // sin namespace SVG
        Assert.False(Validar("").EsOk);
        Assert.False(Validar($"<svg xmlns=\"{Ns}\"/>", "a.xml").EsOk);
        Assert.False(Validar($"<svg xmlns=\"{Ns}\"/>", "a.txt").EsOk);
    }

    [Theory]
    [InlineData("<style>.a{background:\\75rl(http://ejemplo.invalid/x)}</style>")]
    [InlineData("<style>\\40import url(http://ejemplo.invalid/a.css);</style>")]
    [InlineData("<rect style=\"fill:\\75rl(http://ejemplo.invalid/x)\" width=\"1\"/>")]
    [InlineData("<rect style=\"fill:red\\;\" width=\"1\"/>")]
    public void Svg_con_barra_invertida_en_estilo_se_rechaza_porque_los_escapes_CSS_evitan_el_filtro(string interior)
    {
        var xml = $"<svg xmlns=\"{Ns}\" width=\"10\" height=\"10\">{interior}</svg>";
        Assert.Equal(Domain.Comunes.CodigoError.ArchivoInvalido, Validar(xml).Error!.Codigo);
    }

    [Fact]
    public void Svg_con_barra_invertida_fuera_de_estilo_sigue_valido()
    {
        var xml = $"<svg xmlns=\"{Ns}\" width=\"10\" height=\"10\"><text>C:\\ruta</text><rect id=\"a\\b\" style=\"fill:red\"/></svg>";
        Assert.True(Validar(xml).EsOk);
    }

    [Fact]
    public void Svg_demasiado_profundo_se_rechaza_y_uno_en_el_limite_se_acepta()
    {
        string Anidado(int niveles) =>
            $"<svg xmlns=\"{Ns}\">" + string.Concat(Enumerable.Repeat("<g>", niveles - 1)) + string.Concat(Enumerable.Repeat("</g>", niveles - 1)) + "</svg>";

        Assert.True(Validar(Anidado(ValidadorSvg.ProfundidadMaxima)).EsOk);
        Assert.Equal(Domain.Comunes.CodigoError.ArchivoInvalido, Validar(Anidado(ValidadorSvg.ProfundidadMaxima + 1)).Error!.Codigo);
    }

    [Fact]
    public void Svg_con_demasiados_elementos_se_rechaza()
    {
        string Plano(int n) => $"<svg xmlns=\"{Ns}\">" + string.Concat(Enumerable.Repeat("<g/>", n - 1)) + "</svg>";

        Assert.True(Validar(Plano(ValidadorSvg.ElementosMaximos)).EsOk);
        Assert.Equal(Domain.Comunes.CodigoError.ArchivoInvalido, Validar(Plano(ValidadorSvg.ElementosMaximos + 1)).Error!.Codigo);
    }
}
