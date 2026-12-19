using System.Net;
using System.Text.Json;
using TransparenciaPuertoAdela.IntegrationTests;
using TransparenciaPuertoAdela.IntegrationTests.Fase3;

namespace TransparenciaPuertoAdela.RegressionTests;

/// <summary>
/// Regresion: despues del primer guardado, PUT /api/admin/redes-sociales respondia 200 pero no escribia nada
/// (entidades leidas sin seguimiento). Vaciar la URL o desmarcar la opcion no tenia efecto en el portal.
/// </summary>
public class RedesSocialesNoSeActualizabanRegressionTests(PortalFactory fabrica) : IClassFixture<PortalFactory>
{
    [Fact]
    public async Task Vaciar_urls_y_ocultar_despues_del_primer_guardado_se_persiste()
    {
        using var editor = await Ayudas.EditorAsync(fabrica);
        using var anonimo = new ClienteApi(fabrica);

        var primero = await GuardarAsync(editor, "https://www.facebook.com/prueba", "https://www.instagram.com/prueba",
            ["https://www.instagram.com/p/ABC123/"], true, 0);

        var segundo = await GuardarAsync(editor, null, null, [], false, primero.GetProperty("version").GetInt32());

        var publico = await (await anonimo.GetAsync("/api/publico/redes-sociales")).LeerAsync();
        foreach (var r in new[] { segundo, publico })
        {
            Assert.Equal(JsonValueKind.Null, r.GetProperty("facebookUrl").ValueKind);
            Assert.Equal(JsonValueKind.Null, r.GetProperty("instagramUrl").ValueKind);
            Assert.Empty(r.GetProperty("instagramPostsUrls").EnumerateArray());
            Assert.False(r.GetProperty("visibleEnInicio").GetBoolean());
            Assert.Equal(2, r.GetProperty("version").GetInt32());
        }
    }

    private static async Task<JsonElement> GuardarAsync(ClienteApi c, string? facebookUrl, string? instagramUrl,
        string[] instagramPostsUrls, bool visibleEnInicio, int versionEsperada)
    {
        var r = await c.PutAsync("/api/admin/redes-sociales",
            new { facebookUrl, instagramUrl, instagramPostsUrls, visibleEnInicio, versionEsperada });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return await r.LeerAsync();
    }
}
