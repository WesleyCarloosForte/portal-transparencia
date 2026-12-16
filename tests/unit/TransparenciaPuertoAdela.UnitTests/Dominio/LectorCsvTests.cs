using TransparenciaPuertoAdela.Domain.Archivos.Csv;

namespace TransparenciaPuertoAdela.UnitTests.Dominio;

public class LectorCsvTests
{
    [Theory]
    [InlineData("=SUMA(A1)", true)]
    [InlineData("+cmd", true)]
    [InlineData("-cmd", true)]
    [InlineData("@x", true)]
    [InlineData("\tx", true)]
    [InlineData("\rx", true)]
    [InlineData("-5", false)]       // negativo simple: es un numero
    [InlineData("+3,25", false)]
    [InlineData("-1.234,50", false)]
    [InlineData("normal", false)]
    [InlineData("", false)]
    public void Deteccion_de_formulas(string celda, bool esperado) =>
        Assert.Equal(esperado, LectorCsv.EsFormula(celda));

    [Fact]
    public void Vista_previa_advierte_formulas_pero_no_altera_las_celdas_ni_marca_columnas()
    {
        var csv = "NOMBRE;CEDULA;MONTO\nAna;=1+1;-5\nBeto;7654321;@x\n"u8.ToArray();
        var v = GeneradorVistaPreviaCsv.Generar(Guid.NewGuid(), csv, "utf-8");
        Assert.True(v.AdvertenciaFormulas);
        Assert.Equal(2, v.CeldasConFormula);
        Assert.Equal(["NOMBRE", "CEDULA", "MONTO"], v.Encabezado);
        Assert.Equal("=1+1", v.Filas[0][1]);   // no neutralizada
        Assert.Equal(";", v.Separador);
    }

    [Fact]
    public void Vista_previa_limita_filas_y_respeta_la_codificacion()
    {
        var sb = new System.Text.StringBuilder("a;b\n");
        for (var i = 0; i < 50; i++)
        {
            sb.Append(i).Append(";x\n");
        }

        var v = GeneradorVistaPreviaCsv.Generar(Guid.NewGuid(), System.Text.Encoding.UTF8.GetBytes(sb.ToString()), "utf-8");
        Assert.Equal(GeneradorVistaPreviaCsv.FilasMaximas, v.Filas.Count);
        Assert.False(v.AdvertenciaFormulas);
    }
}
