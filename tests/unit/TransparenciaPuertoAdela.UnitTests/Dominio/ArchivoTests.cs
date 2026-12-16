using TransparenciaPuertoAdela.Domain.Archivos;
using TransparenciaPuertoAdela.Domain.Comunes;

namespace TransparenciaPuertoAdela.UnitTests.Dominio;

public class ArchivoTests
{
    [Fact]
    public void Crear_valido_no_tiene_visibilidad_y_queda_sin_escanear()
    {
        var a = Datos.ArchivoCsv();
        Assert.Equal(EstadosEscaneo.NoEscaneado, a.ScanStatus);
        Assert.Equal(Datos.Ana.Id, a.CreadoPor);
        Assert.Null(typeof(Archivo).GetProperty("Visibilidad"));
    }

    [Theory]
    [InlineData("corto", "pdf", "utf-8")]
    [InlineData("0000000000000000000000000000000000000000000000000000000000000000", "exe", null)]
    [InlineData("0000000000000000000000000000000000000000000000000000000000000000", "csv", "latin1")]
    public void Crear_invalido_es_validacion(string sha, string tipo, string? codificacion)
    {
        var r = Archivo.Crear(sha, "k", "n", "application/pdf", tipo, 1, codificacion, Datos.Ana.Id, Datos.Ahora);
        Assert.Equal(CodigoError.Validacion, r.Error!.Codigo);
    }
}
