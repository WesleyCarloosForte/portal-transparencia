using TransparenciaPuertoAdela.Domain.Archivos.Validacion;

namespace TransparenciaPuertoAdela.UnitTests.Dominio;

public class ValidadorPptxTests
{
    private static Dictionary<string, byte[]> PptxMinimo() => new()
    {
        ["[Content_Types].xml"] = "<Types/>"u8.ToArray(),
        ["ppt/presentation.xml"] = "<p:presentation/>"u8.ToArray(),
    };

    private static Domain.Comunes.ResultadoDominio<Domain.Archivos.ResultadoValidacionArchivo> Validar(
        ArchivoFalso f, Dictionary<string, byte[]> zip, string nombre = "a.pptx") =>
        ValidadorArchivos.Validar(f.Crear(ArchivoFalso.Zip(zip)), nombre, null, false, null);

    [Fact]
    public void Pptx_valido_se_acepta_con_su_mime()
    {
        using var f = new ArchivoFalso();
        var r = Validar(f, PptxMinimo());
        Assert.Equal("pptx", r.Valor!.TipoValidado);
        Assert.Equal("application/vnd.openxmlformats-officedocument.presentationml.presentation", r.Valor.MimeType);
    }

    [Fact]
    public void Pptx_sin_parte_de_presentacion_o_con_extension_xlsx_se_rechaza()
    {
        using var f = new ArchivoFalso();
        Assert.False(Validar(f, new() { ["[Content_Types].xml"] = "<Types/>"u8.ToArray(), ["x.txt"] = [1] }).EsOk);
        // Un libro XLSX no es una presentacion aunque se renombre.
        Assert.False(Validar(f, ArchivoFalso.XlsxMinimo()).EsOk);
        // Una presentacion con extension .xlsx tampoco pasa como libro.
        Assert.False(Validar(f, PptxMinimo(), "a.xlsx").EsOk);
    }

    [Fact]
    public void Pptx_con_macros_se_rechaza()
    {
        using var f = new ArchivoFalso();
        var conVba = PptxMinimo();
        conVba["ppt/vbaProject.bin"] = [1, 2, 3];
        Assert.Contains("macros", Validar(f, conVba).Error!.Mensaje);

        var activeX = PptxMinimo();
        activeX["ppt/activeX/activeX1.xml"] = [1];
        Assert.Contains("macros", Validar(f, activeX).Error!.Mensaje);

        var pptm = PptxMinimo();
        pptm["[Content_Types].xml"] = "<Types>application/vnd.ms-powerpoint.presentation.macroEnabled.main+xml</Types>"u8.ToArray();
        Assert.False(Validar(f, pptm).EsOk);
    }

    [Fact]
    public void Pptx_con_rutas_peligrosas_o_zip_bomb_o_truncado_se_rechaza()
    {
        using var f = new ArchivoFalso();
        var ruta = PptxMinimo();
        ruta["../evil.xml"] = [1];
        Assert.False(Validar(f, ruta).EsOk);

        var bomba = PptxMinimo();
        bomba["ppt/media/x.bin"] = new byte[40 * 1024 * 1024];
        Assert.Contains("compresion", Validar(f, bomba).Error!.Mensaje);

        Assert.False(ValidadorArchivos.Validar(f.Crear([0x50, 0x4B, 0x03, 0x04, 9, 9, 9, 9]), "a.pptx", null, false, null).EsOk);
    }
}
