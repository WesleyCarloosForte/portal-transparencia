using System.Net;

namespace TransparenciaPuertoAdela.IntegrationTests.Fase3;

/// <summary>Contrato HTTP del orden/mes/filtros publicos: validacion 400, ruta literal y forma de la respuesta (anonimo).</summary>
public class OrdenFiltrosHttpTests(PortalFactory fabrica) : IClassFixture<PortalFactory>
{
    [Theory]
    [InlineData("mes=0")]
    [InlineData("mes=13")]
    [InlineData("orden=otro")]
    [InlineData("mes=abc")]
    public async Task Listado_rechaza_mes_u_orden_invalidos_con_400(string consulta)
    {
        using var anonimo = new ClienteApi(fabrica);
        Assert.Equal(HttpStatusCode.BadRequest, (await anonimo.GetAsync("/api/publico/publicaciones?" + consulta)).StatusCode);
    }

    [Theory]
    [InlineData("mes=0")]
    [InlineData("mes=13")]
    public async Task Filtros_rechaza_mes_fuera_de_rango_con_400(string consulta)
    {
        using var anonimo = new ClienteApi(fabrica);
        Assert.Equal(HttpStatusCode.BadRequest, (await anonimo.GetAsync("/api/publico/publicaciones/filtros?" + consulta)).StatusCode);
    }

    [Fact]
    public async Task Filtros_es_anonimo_no_choca_con_la_ficha_y_devuelve_las_cuatro_listas()
    {
        using var editor = await Ayudas.EditorAsync(fabrica);
        await Ayudas.PublicadaAsync(editor, "Nomina para filtros");
        using var anonimo = new ClienteApi(fabrica);

        var r = await anonimo.GetAsync("/api/publico/publicaciones/filtros");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await r.LeerAsync();
        foreach (var lista in new[] { "anios", "meses", "tipos", "secciones" })
        {
            Assert.Equal(System.Text.Json.JsonValueKind.Array, j.GetProperty(lista).ValueKind);
        }

        Assert.True(j.GetProperty("secciones").GetArrayLength() >= 1);
        var s = j.GetProperty("secciones")[0];
        Assert.True(s.TryGetProperty("slug", out _) && s.TryGetProperty("nombre", out _) && s.TryGetProperty("total", out _));

        var listado = await (await anonimo.GetAsync("/api/publico/publicaciones?orden=fecha&mes=3")).LeerAsync();
        Assert.True(listado.TryGetProperty("items", out _));
    }
}
