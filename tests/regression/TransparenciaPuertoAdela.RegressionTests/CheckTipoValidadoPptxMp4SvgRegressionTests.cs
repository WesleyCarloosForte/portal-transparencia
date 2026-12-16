using System.IO.Compression;
using System.Net;
using System.Text;
using TransparenciaPuertoAdela.IntegrationTests;

namespace TransparenciaPuertoAdela.RegressionTests;

/// <summary>
/// Regresion F3-VISOR: el validador aceptaba pptx/mp4/svg pero el CHECK ck_archivos_tipo_validado de PostgreSQL
/// solo admitia pdf/csv/xls/xlsx/png/jpeg, de modo que el INSERT fallaba (500) tras validar. Se arregla con la
/// migracion 20261216180000_ArchivosPptxMp4Svg. Datos sinteticos; PostgreSQL real.
/// </summary>
public class CheckTipoValidadoPptxMp4SvgRegressionTests(PortalFactory fabrica) : IClassFixture<PortalFactory>
{
    private static byte[] Mp4()
    {
        var b = new byte[60_000];
        b[3] = 24;
        "ftypisom"u8.CopyTo(b.AsSpan(4));
        new Random(11).NextBytes(b.AsSpan(24));
        return b;
    }

    private static byte[] Svg() => Encoding.UTF8.GetBytes(
        "<?xml version=\"1.0\"?><svg xmlns=\"http://www.w3.org/2000/svg\" width=\"8\" height=\"8\"><rect width=\"4\" height=\"4\"/></svg>");

    private static byte[] Pptx()
    {
        using var ms = new MemoryStream();
        using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true))
        {
            foreach (var (n, c) in new Dictionary<string, string>
            {
                ["[Content_Types].xml"] = "<Types/>",
                ["ppt/presentation.xml"] = "<p:presentation/>",
            })
            {
                using var w = z.CreateEntry(n).Open();
                w.Write(Encoding.UTF8.GetBytes(c));
            }
        }

        return ms.ToArray();
    }

    [Fact]
    public async Task La_restriccion_CHECK_de_la_base_admite_pptx_mp4_y_svg()
    {
        using var _ = fabrica.CreateClient(); // fuerza el arranque y las migraciones
        var def = (string)(await BaseDatosPrueba.EscalarAsync(fabrica.CadenaConexion,
            "SELECT pg_get_constraintdef(oid) FROM pg_constraint WHERE conname = 'ck_archivos_tipo_validado'"))!;
        foreach (var tipo in new[] { "pdf", "csv", "xls", "xlsx", "png", "jpeg", "pptx", "mp4", "svg" })
        {
            Assert.Contains($"'{tipo}'", def);
        }
    }

    [Theory]
    [InlineData("pptx")]
    [InlineData("mp4")]
    [InlineData("svg")]
    public async Task Subir_pptx_mp4_y_svg_se_persiste_con_su_tipo_validado(string ext)
    {
        var (email, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, "editor_publicador");
        using var editor = await SembradoPrueba.IniciarSesionAsync(fabrica, email);
        var bytes = ext switch { "pptx" => Pptx(), "mp4" => Mp4(), _ => Svg() };

        var r = await editor.SubirAsync(bytes, $"muestra-{ext}.{ext}");

        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var id = (await r.LeerAsync()).GetProperty("id").GetGuid();
        var tipo = await BaseDatosPrueba.EscalarAsync(fabrica.CadenaConexion,
            $"SELECT tipo_validado FROM archivos WHERE id = '{id}'");
        Assert.Equal(ext, tipo);
    }
}
