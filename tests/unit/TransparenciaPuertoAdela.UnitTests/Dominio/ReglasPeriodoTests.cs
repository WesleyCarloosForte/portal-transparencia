using TransparenciaPuertoAdela.Domain.Publicaciones;

namespace TransparenciaPuertoAdela.UnitTests.Dominio;

public class ReglasPeriodoTests
{
    [Theory]
    [InlineData("mensual", 1, true)]
    [InlineData("mensual", 12, true)]
    [InlineData("mensual", 0, false)]
    [InlineData("mensual", 13, false)]
    [InlineData("trimestral", 4, true)]
    [InlineData("trimestral", 5, false)]
    [InlineData("cuatrimestral", 3, true)]
    [InlineData("cuatrimestral", 4, false)]
    [InlineData("semestral", 2, true)]
    [InlineData("semestral", 3, false)]
    [InlineData("anual", 99, true)]
    [InlineData("eventual", 7, true)]
    public void Rangos_por_tipo(string tipo, int numero, bool valido)
    {
        Assert.Equal(valido, ReglasPeriodo.Validar(tipo, 2026, numero) is null);
    }

    [Fact]
    public void Todo_puede_ser_nulo()
    {
        Assert.Null(ReglasPeriodo.Validar(null, null, null));
        Assert.Null(ReglasPeriodo.Validar("mensual", null, null));
        Assert.Null(ReglasPeriodo.Validar("anual", null, null));
    }

    [Fact]
    public void Tipo_desconocido_es_error()
    {
        Assert.Contains("tipoPeriodo", ReglasPeriodo.Validar("quincenal", 2026, 1)!.Keys);
    }

    [Fact]
    public void Anio_no_positivo_es_error()
    {
        Assert.Contains("anioPeriodo", ReglasPeriodo.Validar("anual", 0, null)!.Keys);
    }
}
