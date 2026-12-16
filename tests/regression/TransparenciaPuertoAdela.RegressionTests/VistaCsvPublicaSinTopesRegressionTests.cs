using System.Net;
using System.Text;
using TransparenciaPuertoAdela.IntegrationTests;
using TransparenciaPuertoAdela.IntegrationTests.Fase3;

namespace TransparenciaPuertoAdela.RegressionTests;

/// <summary>
/// Regresion F3-VISOR-FIX-BE. Antes, GET /api/publico/publicaciones/{id}/archivos/{id}/csv (anonimo) abria y recorria el
/// archivo completo sin tope de tamano (un CSV de 200 MB saturaba la API), y no habia tope de largo de celda ni de columnas.
/// Con la configuracion por defecto: mas de 20 MB devuelve 413 csv_demasiado_grande; celdas de mas de 10.000 caracteres se
/// recortan con "…" y mas de 500 columnas devuelven 422 csv_demasiadas_columnas. Datos sinteticos; PostgreSQL real.
/// </summary>
public class VistaCsvPublicaSinTopesRegressionTests(PortalFactory fabrica) : IClassFixture<PortalFactory>
{
    private static string Url(Guid pub, Guid arch, string accion = "csv") => $"/api/publico/publicaciones/{pub}/archivos/{arch}/{accion}";

    [Fact]
    public async Task I1_csv_de_mas_de_20_MB_no_se_abre_para_la_vista_tabular_y_se_sigue_descargando()
    {
        using var editor = await Ayudas.EditorAsync(fabrica);
        using var anonimo = new ClienteApi(fabrica);
        var relleno = new string('a', 1000);
        var sb = new StringBuilder("NOMBRE;DETALLE\n", 22 * 1024 * 1024);
        while (sb.Length < 21 * 1024 * 1024)
        {
            sb.Append("Persona;").Append(relleno).Append('\n');
        }

        var bytes = new UTF8Encoding(false).GetBytes(sb.ToString());
        Assert.True(bytes.Length > 20 * 1024 * 1024);
        var (pub, arch) = await Ayudas.PublicadaConArchivoAsync(editor, "Csv de 21 MB", bytes, "grande.csv");

        var r = await anonimo.GetAsync(Url(pub, arch));
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, r.StatusCode);
        Assert.Equal("csv_demasiado_grande", (await r.LeerAsync()).GetProperty("codigo").GetString());

        var descarga = await anonimo.GetAsync(Url(pub, arch, "descargar"));
        Assert.Equal(HttpStatusCode.OK, descarga.StatusCode);
        Assert.Equal(bytes.Length, (await descarga.Content.ReadAsByteArrayAsync()).Length);
    }

    [Fact]
    public async Task I2_celdas_de_mas_de_10000_caracteres_se_recortan_y_mas_de_500_columnas_son_422()
    {
        using var editor = await Ayudas.EditorAsync(fabrica);
        using var anonimo = new ClienteApi(fabrica);

        var larga = new string('x', 12_000);
        var (pub, arch) = await Ayudas.PublicadaConArchivoAsync(editor, "Celda larga", Encoding.UTF8.GetBytes($"A;B\n{larga};ok\n"));
        var p = await (await anonimo.GetAsync(Url(pub, arch))).LeerAsync();
        var celda = p.GetProperty("filas")[0][0].GetString()!;
        Assert.Equal(10_001, celda.Length);
        Assert.EndsWith("…", celda);

        var ancha = string.Join(';', Enumerable.Range(0, 501).Select(i => "C" + i)) + "\n" + string.Join(';', Enumerable.Range(0, 501)) + "\n";
        var (pub2, arch2) = await Ayudas.PublicadaConArchivoAsync(editor, "Ancha", Encoding.UTF8.GetBytes(ancha));
        var r = await anonimo.GetAsync(Url(pub2, arch2));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, r.StatusCode);
        Assert.Equal("csv_demasiadas_columnas", (await r.LeerAsync()).GetProperty("codigo").GetString());
    }
}
