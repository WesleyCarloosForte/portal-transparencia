using TransparenciaPuertoAdela.Domain.Archivos;

namespace TransparenciaPuertoAdela.UnitTests.Dominio;

public class PoliticaVisualizacionTests
{
    [Theory]
    [InlineData("pdf", true)]
    [InlineData("png", true)]
    [InlineData("jpeg", true)]
    [InlineData("svg", true)]
    [InlineData("mp4", true)]
    [InlineData("csv", true)]
    [InlineData("xls", false)]
    [InlineData("xlsx", false)]
    [InlineData("pptx", false)]
    [InlineData("exe", false)]
    public void Solo_la_lista_cerrada_se_ve_en_linea(string tipo, bool esperado) =>
        Assert.Equal(esperado, PoliticaVisualizacion.PuedeVerseEnLinea(tipo));
}
