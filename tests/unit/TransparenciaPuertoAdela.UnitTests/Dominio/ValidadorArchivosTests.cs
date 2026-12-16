using System.Text;
using TransparenciaPuertoAdela.Domain.Archivos;
using TransparenciaPuertoAdela.Domain.Archivos.Validacion;
using TransparenciaPuertoAdela.Domain.Comunes;

namespace TransparenciaPuertoAdela.UnitTests.Dominio;

public class ValidadorArchivosTests
{
    private static ResultadoDominio<ResultadoValidacionArchivo> Validar(ArchivoTemporal t, string nombre,
        string? cod = null, bool confirmar = false, string? sep = null) =>
        ValidadorArchivos.Validar(t, nombre, cod, confirmar, sep);

    [Fact]
    public void Pdf_png_y_jpeg_se_validan_por_firma_y_su_extension_debe_coincidir()
    {
        using var f = new ArchivoFalso();
        Assert.Equal("pdf", Validar(f.Crear("%PDF-1.7 prueba"u8.ToArray()), "a.pdf").Valor!.TipoValidado);
        Assert.Equal("png", Validar(f.Crear([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2]), "a.png").Valor!.TipoValidado);
        Assert.Equal("jpeg", Validar(f.Crear([0xFF, 0xD8, 0xFF, 0xE0, 1]), "a.JPG").Valor!.TipoValidado);
        Assert.Equal("jpeg", Validar(f.Crear([0xFF, 0xD8, 0xFF, 0xE0, 1]), "a.jpeg").Valor!.TipoValidado);
    }

    [Theory]
    [InlineData("a.pdf")]
    [InlineData("a.csv")]
    [InlineData("a.xlsx")]
    public void Extension_falsa_se_rechaza(string nombre)
    {
        using var f = new ArchivoFalso();
        var png = f.Crear([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2]);
        var r = Validar(png, nombre);
        Assert.Equal(CodigoError.ArchivoInvalido, r.Error!.Codigo);
    }

    [Fact]
    public void Tipo_desconocido_o_ejecutable_se_rechaza_aunque_se_llame_csv_o_no()
    {
        using var f = new ArchivoFalso();
        Assert.False(Validar(f.Texto("hola"), "a.exe").EsOk);
        Assert.False(Validar(f.Texto("hola"), "sin-extension").EsOk);
        Assert.False(Validar(f.Crear("MZ\u0090\0"u8.ToArray()), "a.csv").EsOk); // NUL
    }

    [Fact]
    public void Xlsx_minimo_valido_y_con_macros_o_estructura_rota_invalido()
    {
        using var f = new ArchivoFalso();
        Assert.Equal("xlsx", Validar(f.Crear(ArchivoFalso.Zip(ArchivoFalso.XlsxMinimo())), "a.xlsx").Valor!.TipoValidado);

        var conMacro = ArchivoFalso.XlsxMinimo();
        conMacro["xl/vbaProject.bin"] = [1, 2, 3];
        Assert.Contains("macros", Validar(f.Crear(ArchivoFalso.Zip(conMacro)), "a.xlsx").Error!.Mensaje);

        var macroEnabled = ArchivoFalso.XlsxMinimo();
        macroEnabled["[Content_Types].xml"] = "<Types>application/vnd.ms-excel.sheet.macroEnabled.main+xml</Types>"u8.ToArray();
        Assert.False(Validar(f.Crear(ArchivoFalso.Zip(macroEnabled)), "a.xlsx").EsOk);

        Assert.False(Validar(f.Crear(ArchivoFalso.Zip(new Dictionary<string, byte[]> { ["x.txt"] = [1] })), "a.xlsx").EsOk);
        Assert.False(Validar(f.Crear([0x50, 0x4B, 0x03, 0x04, 9, 9, 9, 9]), "a.xlsx").EsOk); // zip truncado
    }

    [Fact]
    public void Zip_bomb_se_rechaza_por_razon_de_compresion()
    {
        using var f = new ArchivoFalso();
        var bomba = ArchivoFalso.XlsxMinimo();
        bomba["xl/worksheets/sheet1.xml"] = new byte[40 * 1024 * 1024]; // 40 MB de ceros comprimen ~40 KB
        var r = Validar(f.Crear(ArchivoFalso.Zip(bomba)), "a.xlsx");
        Assert.Contains("compresion", r.Error!.Mensaje);
    }

    [Fact]
    public void Xlsx_con_rutas_peligrosas_se_rechaza()
    {
        using var f = new ArchivoFalso();
        var malo = ArchivoFalso.XlsxMinimo();
        malo["../evil.xml"] = [1];
        Assert.False(Validar(f.Crear(ArchivoFalso.Zip(malo)), "a.xlsx").EsOk);
    }

    [Fact]
    public void Xls_valido_requiere_flujo_workbook_y_sin_vba()
    {
        using var f = new ArchivoFalso();
        Assert.Equal("xls", Validar(f.Crear(ArchivoFalso.Ole2(("Workbook", 2))), "a.xls").Valor!.TipoValidado);
        Assert.Equal("xls", Validar(f.Crear(ArchivoFalso.Ole2(("Book", 2))), "a.xls").Valor!.TipoValidado);

        // Misma firma OLE2 pero no es un libro (p. ej. un .doc): se rechaza.
        Assert.Contains("Workbook", Validar(f.Crear(ArchivoFalso.Ole2(("WordDocument", 2))), "a.xls").Error!.Mensaje);
        Assert.Contains("macros", Validar(f.Crear(ArchivoFalso.Ole2(("Workbook", 2), ("_VBA_PROJECT_CUR", 1))), "a.xls").Error!.Mensaje);
        Assert.False(Validar(f.Crear(ArchivoFalso.Ole2(("Workbook", 2))), "a.xlsx").EsOk);
        // Truncado.
        Assert.False(Validar(f.Crear(ArchivoFalso.Ole2(("Workbook", 2))[..700]), "a.xls").EsOk);
    }

    [Fact]
    public void Csv_con_punto_y_coma_o_coma_encabezado_y_columnas_consistentes()
    {
        using var f = new ArchivoFalso();
        var pc = Validar(f.Texto("NOMBRE;CEDULA;CORREO ELECTRONICO\nAna Prueba;1.234.567;ana@prueba.invalid\nBeto Prueba;7.654.321;beto@prueba.invalid\n"), "n.csv");
        Assert.Equal("csv", pc.Valor!.TipoValidado);
        Assert.Equal("utf-8", pc.Valor.Codificacion);
        Assert.Equal("utf-8", Validar(f.Texto("a,b\n1,2\n"), "n.csv").Valor!.Codificacion);
    }

    [Fact]
    public void Csv_con_bom_se_registra_utf8_bom_y_comillas_con_saltos_se_aceptan()
    {
        using var f = new ArchivoFalso();
        Assert.Equal("utf-8-bom", Validar(f.Texto("a;b\r\n1;2\r\n", bom: true), "n.csv").Valor!.Codificacion);
        Assert.True(Validar(f.Texto("a;b\n\"x;\ny\";2\n"), "n.csv").EsOk);
        Assert.True(Validar(f.Texto("a;b\n\"x\"\"q\";-5\n"), "n.csv").EsOk);
    }

    [Theory]
    [InlineData("a;b\n1;2;3\n")]          // columnas inconsistentes
    [InlineData("a;b\n1\n")]
    [InlineData("a;b\n\"1;2\n")]          // comilla sin cerrar
    [InlineData("")]                      // vacio
    [InlineData("solo-una-columna\nx\n")] // sin separador detectable
    public void Csv_invalido_se_rechaza(string texto)
    {
        using var f = new ArchivoFalso();
        Assert.False(Validar(f.Texto(texto), "n.csv").EsOk);
    }

    [Fact]
    public void Csv_con_nul_o_utf16_se_rechaza()
    {
        using var f = new ArchivoFalso();
        Assert.False(Validar(f.Crear(Encoding.Unicode.GetBytes("a;b\n1;2\n")), "n.csv").EsOk);
        Assert.False(Validar(f.Crear("a;b\n1;\02\n"u8.ToArray()), "n.csv").EsOk);
    }

    [Fact]
    public void Windows1252_solo_con_confirmacion_explicita()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var w1252 = Encoding.GetEncoding(1252);
        using var f = new ArchivoFalso();
        var t = f.Texto("NOMBRE;DEPENDENCIA\nJosé Núñez;Administración\n", w1252);

        // Sin declarar: no es UTF-8 valido y el mensaje orienta.
        var sin = Validar(t, "n.csv");
        Assert.Contains("Windows-1252", sin.Error!.Mensaje);
        // Declarado sin confirmar.
        Assert.Contains("confirmarCodificacion", Validar(t, "n.csv", "windows-1252", false).Error!.Campos!.Keys);
        // Declarado y confirmado.
        Assert.Equal("windows-1252", Validar(t, "n.csv", "windows-1252", true).Valor!.Codificacion);
        // Codificacion inventada.
        Assert.False(Validar(t, "n.csv", "latin9", true).EsOk);
    }

    [Fact]
    public void Separador_explicito_se_respeta_y_uno_invalido_se_rechaza()
    {
        using var f = new ArchivoFalso();
        Assert.True(Validar(f.Texto("a;b\n1;2\n"), "n.csv", sep: ";").EsOk);
        Assert.False(Validar(f.Texto("a|b\n1|2\n"), "n.csv", sep: "|").EsOk);
    }

    [Fact]
    public void El_archivo_no_se_modifica_al_validar()
    {
        using var f = new ArchivoFalso();
        var t = f.Texto("CEDULA;CORREO ELECTRONICO\n1.234.567;ana@prueba.invalid\n");
        var antes = File.ReadAllBytes(t.Ruta);
        Assert.True(Validar(t, "n.csv").EsOk);
        Assert.Equal(antes, File.ReadAllBytes(t.Ruta));
    }
}
