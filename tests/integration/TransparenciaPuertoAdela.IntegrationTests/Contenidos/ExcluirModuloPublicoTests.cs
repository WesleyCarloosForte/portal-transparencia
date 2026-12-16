using System.Net;
using System.Text.Json;
using TransparenciaPuertoAdela.IntegrationTests.Fase3;

namespace TransparenciaPuertoAdela.IntegrationTests.Contenidos;

/// <summary>excluirModuloSlug en el listado y en los filtros publicos (en SQL: totales y conteos incluidos).</summary>
public class ExcluirModuloPublicoTests(PortalFactory fabrica) : IClassFixture<PortalFactory>
{
    [Fact]
    public async Task Excluir_un_modulo_lo_saca_del_listado_los_totales_y_los_conteos_de_filtros()
    {
        using var editor = await Ayudas.EditorAsync(fabrica);
        var modA = await Ayudas.ModuloAsync(editor, "Modulo A excl");
        var modB = await Ayudas.ModuloAsync(editor, "Modulo B excl");
        var slugA = modA.GetProperty("slug").GetString()!;
        var slugB = modB.GetProperty("slug").GetString()!;

        async Task PublicarAsync(string titulo, params JsonElement[] modulos)
        {
            var archivo = await Ayudas.SubirOkAsync(editor);
            var cuerpo = new
            {
                titulo, resumen = "r", referencia = "REF", procedencia = (string?)null, tipoDocumento = "nomina",
                dependencia = "Dep", fechaDocumento = "2026-03-01", tipoPeriodo = "mensual", anioPeriodo = 2026, numeroPeriodo = 3,
                modulosIds = modulos.Select(m => m.GetProperty("id").GetGuid()).ToArray(),
                archivos = new[] { new { archivoId = archivo.GetProperty("id").GetGuid(), orden = 1, etiqueta = "Marzo" } },
            };
            var r = await editor.PostAsync("/api/admin/publicaciones", cuerpo);
            Assert.Equal(HttpStatusCode.Created, r.StatusCode);
            var f = await r.LeerAsync();
            f = await Ayudas.TransicionAsync(editor, f, "enviar-revision");
            f = await Ayudas.TransicionAsync(editor, f, "aprobar");
            await Ayudas.TransicionAsync(editor, f, "publicar");
        }

        await PublicarAsync("SOLO-A", modA);
        await PublicarAsync("SOLO-B", modB);
        await PublicarAsync("EN-AMBOS", modA, modB);

        using var anonimo = new ClienteApi(fabrica);
        string[] Titulos(JsonElement j) => j.GetProperty("items").EnumerateArray().Select(e => e.GetProperty("titulo").GetString()!).Order().ToArray();

        var sin = await (await anonimo.GetAsync($"/api/publico/publicaciones?tamano=50&moduloSlug={slugA}")).LeerAsync();
        Assert.Equal(["EN-AMBOS", "SOLO-A"], Titulos(sin));

        var excl = await (await anonimo.GetAsync($"/api/publico/publicaciones?tamano=50&excluirModuloSlug={slugA}")).LeerAsync();
        Assert.Equal(["SOLO-B"], Titulos(excl));
        Assert.Equal(1, excl.GetProperty("total").GetInt32());

        // Excluir y pedir el mismo modulo: no queda nada.
        var vacio = await (await anonimo.GetAsync($"/api/publico/publicaciones?moduloSlug={slugA}&excluirModuloSlug={slugA}")).LeerAsync();
        Assert.Equal(0, vacio.GetProperty("total").GetInt32());

        // Slug inexistente: no excluye nada.
        var nada = await (await anonimo.GetAsync("/api/publico/publicaciones?tamano=50&excluirModuloSlug=no-existe")).LeerAsync();
        Assert.Contains("SOLO-A", Titulos(nada));
        Assert.Contains("SOLO-B", Titulos(nada));

        var filtros = await (await anonimo.GetAsync($"/api/publico/publicaciones/filtros?excluirModuloSlug={slugA}")).LeerAsync();
        var secciones = filtros.GetProperty("secciones").EnumerateArray().ToDictionary(s => s.GetProperty("slug").GetString()!, s => s.GetProperty("total").GetInt32());
        Assert.False(secciones.ContainsKey(slugA));
        Assert.Equal(1, secciones[slugB]);
        Assert.Equal(1, filtros.GetProperty("anios").EnumerateArray().Single(a => a.GetProperty("valor").GetInt32() == 2026).GetProperty("total").GetInt32());
        Assert.Equal(1, filtros.GetProperty("tipos").EnumerateArray().Single(t => t.GetProperty("valor").GetString() == "nomina").GetProperty("total").GetInt32());

        var filtrosTodos = await (await anonimo.GetAsync("/api/publico/publicaciones/filtros")).LeerAsync();
        var todas = filtrosTodos.GetProperty("secciones").EnumerateArray().ToDictionary(s => s.GetProperty("slug").GetString()!, s => s.GetProperty("total").GetInt32());
        Assert.Equal(2, todas[slugA]);
        Assert.Equal(2, todas[slugB]);
    }

    [Fact]
    public async Task Excluir_con_un_slug_demasiado_largo_es_400_en_listado_y_filtros()
    {
        using var anonimo = new ClienteApi(fabrica);
        var largo = new string('a', 101);
        Assert.Equal(HttpStatusCode.BadRequest, (await anonimo.GetAsync("/api/publico/publicaciones?excluirModuloSlug=" + largo)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await anonimo.GetAsync("/api/publico/publicaciones/filtros?excluirModuloSlug=" + largo)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await anonimo.GetAsync("/api/publico/publicaciones?excluirModuloSlug=" + new string('a', 100))).StatusCode);
    }
}
