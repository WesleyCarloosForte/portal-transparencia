using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using TransparenciaPuertoAdela.Api.Infraestructura;

namespace TransparenciaPuertoAdela.IntegrationTests.Fase3;

/// <summary>F3-VISOR-FIX-BE: tope de tamano, concurrencia, limite por IP y cache de la vista tabular publica de CSV.</summary>
public class VisorCsvLimitesTests
{
    private static string Url(Guid pub, Guid arch, string accion = "csv", string consulta = "") =>
        $"/api/publico/publicaciones/{pub}/archivos/{arch}/{accion}{consulta}";

    private static byte[] Csv(int filas)
    {
        var sb = new StringBuilder("NOMBRE;CEDULA;MONTO\n");
        for (var i = 1; i <= filas; i++)
        {
            sb.Append($"Persona {i};{i};{i * 10}\n");
        }

        return new UTF8Encoding(false).GetBytes(sb.ToString());
    }

    [Fact]
    public async Task Csv_mayor_al_tope_es_413_con_codigo_y_la_descarga_sigue_funcionando()
    {
        using var f = PortalFactory.Con(ajustes: new Dictionary<string, string> { ["VistaCsv:TamanoMaximoBytes"] = "2000" });
        using var editor = await Ayudas.EditorAsync(f);
        using var anonimo = new ClienteApi(f);
        var grande = Csv(300);
        var chico = Csv(10);
        var (pubG, archG) = await Ayudas.PublicadaConArchivoAsync(editor, "Csv grande", grande);
        var (pubC, archC) = await Ayudas.PublicadaConArchivoAsync(editor, "Csv chico", chico);
        Assert.True(grande.Length > 2000 && chico.Length < 2000);

        var r = await anonimo.GetAsync(Url(pubG, archG));
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, r.StatusCode);
        var p = await r.LeerAsync();
        Assert.Equal("csv_demasiado_grande", p.GetProperty("codigo").GetString());
        Assert.Equal(413, p.GetProperty("status").GetInt32());
        Assert.Contains("Descárguelo", p.GetProperty("detail").GetString());

        var descarga = await anonimo.GetAsync(Url(pubG, archG, "descargar"));
        Assert.Equal(HttpStatusCode.OK, descarga.StatusCode);
        Assert.Equal(grande, await descarga.Content.ReadAsByteArrayAsync());

        Assert.Equal(HttpStatusCode.OK, (await anonimo.GetAsync(Url(pubC, archC))).StatusCode);
    }

    [Fact]
    public async Task Columnas_de_mas_son_422_y_celdas_largas_se_recortan_solo_en_la_vista()
    {
        using var f = new PortalFactory();
        using var ed = await Ayudas.EditorAsync(f);
        using var anonimo = new ClienteApi(f);
        var ancha = Encoding.UTF8.GetBytes(string.Join(';', Enumerable.Range(0, 501).Select(i => "C" + i)) + "\n" + string.Join(';', Enumerable.Range(0, 501)) + "\n");
        var (pub, arch) = await Ayudas.PublicadaConArchivoAsync(ed, "Ancha", ancha);
        var r = await anonimo.GetAsync(Url(pub, arch));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, r.StatusCode);
        Assert.Equal("csv_demasiadas_columnas", (await r.LeerAsync()).GetProperty("codigo").GetString());

        var larga = new string('x', 12_000);
        var bytes = Encoding.UTF8.GetBytes($"A;B\n{larga};ok\n");
        var (pub2, arch2) = await Ayudas.PublicadaConArchivoAsync(ed, "Celda larga", bytes);
        var p = await (await anonimo.GetAsync(Url(pub2, arch2))).LeerAsync();
        Assert.Equal(new string('x', 10_000) + "…", p.GetProperty("filas")[0][0].GetString());
        var original = await anonimo.GetAsync(Url(pub2, arch2, "descargar"));
        Assert.Equal(bytes, await original.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Concurrencia_agotada_responde_503_con_retry_after_y_se_recupera_al_liberar()
    {
        using var f = PortalFactory.Con(ajustes: new Dictionary<string, string> { ["VistaCsv:ConcurrenciaMaxima"] = "1" });
        using var editor = await Ayudas.EditorAsync(f);
        using var anonimo = new ClienteApi(f);
        var (pub, arch) = await Ayudas.PublicadaConArchivoAsync(editor, "Concurrencia", Csv(5));
        var limitador = f.Services.GetRequiredService<LimitadorVistaCsv>();

        using (var cupo = limitador.Intentar())
        {
            Assert.NotNull(cupo);
            var r = await anonimo.GetAsync(Url(pub, arch));
            Assert.Equal(HttpStatusCode.ServiceUnavailable, r.StatusCode);
            Assert.True(int.Parse(r.Headers.GetValues("Retry-After").Single()) >= 1);
            Assert.Equal("csv_ocupado", (await r.LeerAsync()).GetProperty("codigo").GetString());
            // La descarga no usa ese limite.
            Assert.Equal(HttpStatusCode.OK, (await anonimo.GetAsync(Url(pub, arch, "descargar"))).StatusCode);
        }

        Assert.Equal(HttpStatusCode.OK, (await anonimo.GetAsync(Url(pub, arch))).StatusCode);
        using var libre = limitador.Intentar();
        Assert.NotNull(libre); // el cupo de la lectura se libero
    }

    [Fact]
    public async Task Limite_por_ip_propio_del_endpoint_csv_devuelve_429_con_retry_after()
    {
        using var f = PortalFactory.Con(limitePublico: 3);
        using var editor = await Ayudas.EditorAsync(f);
        using var anonimo = new ClienteApi(f);
        var (pub, arch) = await Ayudas.PublicadaConArchivoAsync(editor, "Limite", Csv(5));
        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await anonimo.GetAsync(Url(pub, arch))).StatusCode);
        }

        var r = await anonimo.GetAsync(Url(pub, arch));
        Assert.Equal(HttpStatusCode.TooManyRequests, r.StatusCode);
        Assert.True(r.Headers.Contains("Retry-After"));
    }

    [Fact]
    public async Task Cache_guarda_separador_y_total_por_sha256_pero_nunca_salta_la_autorizacion()
    {
        using var f = new PortalFactory();
        using var editor = await Ayudas.EditorAsync(f);
        using var anonimo = new ClienteApi(f);
        var bytes = Csv(120);
        var (pub, arch) = await Ayudas.PublicadaConArchivoAsync(editor, "Cache", bytes);
        var (otraPub, _) = await Ayudas.PublicadaConArchivoAsync(editor, "Otra", Csv(3));

        var p1 = await (await anonimo.GetAsync(Url(pub, arch))).LeerAsync();
        Assert.Equal(120, p1.GetProperty("totalFilas").GetInt32());
        var sha = Convert.ToHexStringLower(SHA256.HashData(bytes));
        var cache = f.Services.GetRequiredService<CacheVistaCsv>();
        var guardado = cache.Obtener(sha, "utf-8");
        Assert.NotNull(guardado);
        Assert.Equal(120, guardado!.TotalFilas);
        Assert.Equal(';', guardado.Separador);

        // Con la cache llena: pagina 3 correcta y mismo total.
        var p3 = await (await anonimo.GetAsync(Url(pub, arch, consulta: "?pagina=3&tamano=50"))).LeerAsync();
        Assert.Equal(20, p3.GetProperty("filas").GetArrayLength());
        Assert.Equal(120, p3.GetProperty("totalFilas").GetInt32());

        // Un archivo que no pertenece a esa publicacion sigue siendo 404 aunque su sha este en cache.
        Assert.Equal(HttpStatusCode.NotFound, (await anonimo.GetAsync(Url(otraPub, arch))).StatusCode);

        // Retirar la publicacion: 404 aun con la cache poblada.
        var ficha = await (await editor.GetAsync($"/api/admin/publicaciones/{pub}")).LeerAsync();
        var archivar = await editor.PostAsync($"/api/admin/publicaciones/{pub}/archivar",
            new { versionEsperada = ficha.GetProperty("tokenConcurrencia").GetInt32() });
        Assert.Equal(HttpStatusCode.OK, archivar.StatusCode);
        Assert.NotNull(cache.Obtener(sha, "utf-8"));
        Assert.Equal(HttpStatusCode.NotFound, (await anonimo.GetAsync(Url(pub, arch))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await anonimo.GetAsync(Url(pub, arch, "descargar"))).StatusCode);
    }
}
