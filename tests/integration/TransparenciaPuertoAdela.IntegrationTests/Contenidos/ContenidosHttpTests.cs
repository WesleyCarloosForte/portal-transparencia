using System.Net;
using System.Text.Json;
using TransparenciaPuertoAdela.Contracts.Seguridad;
using TransparenciaPuertoAdela.Security.Autorizacion;

namespace TransparenciaPuertoAdela.IntegrationTests.Contenidos;

/// <summary>Contenidos institucionales por HTTP: API publica anonima, panel con permisos, CSRF, concurrencia y validacion de enlaces.</summary>
public class ContenidosHttpTests(PortalFactory fabrica) : IClassFixture<PortalFactory>
{
    private static object Nuevo(string clave, string? enlace = null, string grupo = "servicio") => new
    {
        clave,
        grupo,
        categoria = "Pruebas",
        titulo = "Titulo " + clave,
        texto = "Texto de prueba.",
        enlace,
        pendienteConfirmacion = false,
        orden = 50,
        visible = true,
    };

    private static string ClaveUnica() => "prueba-" + Guid.NewGuid().ToString("N")[..10];

    [Fact]
    public async Task Publico_anonimo_devuelve_la_siembra_inicial_y_filtra_por_grupo()
    {
        using var anonimo = new ClienteApi(fabrica);
        // Otras pruebas de esta clase crean contenidos "prueba-*" en la misma base: se ignoran aqui.
        static JsonElement[] Sembrados(JsonElement j) =>
            j.EnumerateArray().Where(e => !e.GetProperty("clave").GetString()!.StartsWith("prueba-", StringComparison.Ordinal)).ToArray();

        var todos = await (await anonimo.GetAsync("/api/publico/contenidos")).LeerAsync();
        Assert.Equal(14, Sembrados(todos).Length);

        var servicios = await (await anonimo.GetAsync("/api/publico/contenidos?grupo=servicio")).LeerAsync();
        Assert.All(servicios.EnumerateArray(), e => Assert.Equal("servicio", e.GetProperty("grupo").GetString()));
        Assert.Equal(["servicio-impuesto-inmobiliario", "servicio-patente-comercial", "servicio-licencia-de-conducir",
            "servicio-obras-y-construcciones", "servicio-consultas-y-solicitudes", "servicio-documentos-municipales"],
            Sembrados(servicios).Select(e => e.GetProperty("clave").GetString()!).ToArray());

        var contacto = await (await anonimo.GetAsync("/api/publico/contenidos?grupo=contacto")).LeerAsync();
        Assert.Equal(4, Sembrados(contacto).Length);
        Assert.All(Sembrados(contacto), e =>
        {
            Assert.Equal(string.Empty, e.GetProperty("texto").GetString());
            Assert.True(e.GetProperty("pendienteConfirmacion").GetBoolean());
        });

        var docs = servicios.EnumerateArray().Single(e => e.GetProperty("clave").GetString() == "servicio-documentos-municipales");
        Assert.Equal("/transparencia", docs.GetProperty("enlace").GetString());
        Assert.False(docs.GetProperty("pendienteConfirmacion").GetBoolean());
        // El contrato publico no expone identificadores ni datos de edicion.
        Assert.False(docs.TryGetProperty("id", out _));
        Assert.False(docs.TryGetProperty("editadoPor", out _));
    }

    [Theory]
    [InlineData("otro")]
    [InlineData("SERVICIO")]
    [InlineData("'; drop table x;--")]
    public async Task Grupo_invalido_es_400_en_publico_y_en_panel(string grupo)
    {
        using var anonimo = new ClienteApi(fabrica);
        Assert.Equal(HttpStatusCode.BadRequest, (await anonimo.GetAsync("/api/publico/contenidos?grupo=" + Uri.EscapeDataString(grupo))).StatusCode);
        using var editor = await Fase3.Ayudas.EditorAsync(fabrica);
        Assert.Equal(HttpStatusCode.BadRequest, (await editor.GetAsync("/api/admin/contenidos?grupo=" + Uri.EscapeDataString(grupo))).StatusCode);
    }

    [Fact]
    public async Task Panel_anonimo_es_401_y_sin_permiso_de_escritura_es_403()
    {
        using var anonimo = new ClienteApi(fabrica);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync("/api/admin/contenidos")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.PostAsync("/api/admin/contenidos", Nuevo(ClaveUnica()), conCsrf: false)).StatusCode);

        foreach (var rol in new[] { Roles.AuditorUta, Roles.ResponsableArea })
        {
            using var c = await Fase3.Ayudas.EditorAsync(fabrica, rol);
            Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/admin/contenidos")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsync("/api/admin/contenidos", Nuevo(ClaveUnica()))).StatusCode);
            var id = Guid.NewGuid();
            Assert.Equal(HttpStatusCode.Forbidden, (await c.PutAsync($"/api/admin/contenidos/{id}", new { })).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsync($"/api/admin/contenidos/{id}/visibilidad", new { visible = false, versionEsperada = 1 })).StatusCode);
        }
    }

    [Fact]
    public void Los_roles_existentes_reciben_los_permisos_nuevos_igual_que_modulos()
    {
        foreach (var rol in new[] { Roles.SuperadministradorTecnico, Roles.AdministradorInstitucional, Roles.EditorPublicador,
                     Roles.ResponsableArea, Roles.AuditorUta })
        {
            var permisos = MapaPermisos.PermisosDe([rol]);
            Assert.Contains(Permisos.ContenidosRead, permisos);
            Assert.Equal(permisos.Contains(Permisos.ModulesWrite), permisos.Contains(Permisos.ContenidosWrite));
        }
    }

    [Fact]
    public async Task Mutaciones_sin_csrf_son_400()
    {
        using var editor = await Fase3.Ayudas.EditorAsync(fabrica);
        Assert.Equal(HttpStatusCode.BadRequest, (await editor.PostAsync("/api/admin/contenidos", Nuevo(ClaveUnica()), conCsrf: false)).StatusCode);
        var c = await CrearAsync(editor, Nuevo(ClaveUnica()));
        var id = c.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.BadRequest, (await editor.PutAsync($"/api/admin/contenidos/{id}", new { titulo = "x", versionEsperada = 1 }, conCsrf: false)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await editor.PostAsync($"/api/admin/contenidos/{id}/visibilidad", new { visible = false, versionEsperada = 1 }, conCsrf: false)).StatusCode);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("//evil.example/x")]
    [InlineData("http://ejemplo.invalid/a")]
    [InlineData("data:text/html;base64,AAAA")]
    [InlineData("/ruta con espacio")]
    [InlineData("/ok\\malo")]
    [InlineData("https://usuario:clave@ejemplo.invalid/")]
    [InlineData("ftp://ejemplo.invalid/")]
    public async Task Enlaces_invalidos_son_400_al_crear_y_al_editar(string enlace)
    {
        using var editor = await Fase3.Ayudas.EditorAsync(fabrica);
        var r = await editor.PostAsync("/api/admin/contenidos", Nuevo(ClaveUnica(), enlace));
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);

        var c = await CrearAsync(editor, Nuevo(ClaveUnica()));
        var put = await editor.PutAsync($"/api/admin/contenidos/{c.GetProperty("id").GetGuid()}", new
        {
            categoria = (string?)null, titulo = "T", texto = "t", enlace, pendienteConfirmacion = false, orden = 1, visible = true,
            versionEsperada = c.GetProperty("tokenConcurrencia").GetInt32(),
        });
        Assert.Equal(HttpStatusCode.BadRequest, put.StatusCode);
    }

    [Theory]
    [InlineData("/transparencia")]
    [InlineData("/transparencia/nominas?x=1")]
    [InlineData("https://ejemplo.invalid/pagina")]
    public async Task Enlaces_validos_se_aceptan(string enlace)
    {
        using var editor = await Fase3.Ayudas.EditorAsync(fabrica);
        var c = await CrearAsync(editor, Nuevo(ClaveUnica(), enlace));
        Assert.Equal(enlace, c.GetProperty("enlace").GetString());
    }

    [Fact]
    public async Task Texto_con_marcado_clave_invalida_y_clave_duplicada_se_rechazan()
    {
        using var editor = await Fase3.Ayudas.EditorAsync(fabrica);
        var conMarcado = new { clave = ClaveUnica(), grupo = "servicio", titulo = "T", texto = "<script>x</script>", pendienteConfirmacion = false, orden = 1 };
        Assert.Equal(HttpStatusCode.BadRequest, (await editor.PostAsync("/api/admin/contenidos", conMarcado)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await editor.PostAsync("/api/admin/contenidos", Nuevo("Clave Invalida"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await editor.PostAsync("/api/admin/contenidos", Nuevo(ClaveUnica(), grupo: "otro"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await editor.PostAsync("/api/admin/contenidos",
            new { clave = ClaveUnica(), grupo = "servicio", titulo = "T", texto = new string('a', 4001), pendienteConfirmacion = false, orden = 1 })).StatusCode);

        var clave = ClaveUnica();
        await CrearAsync(editor, Nuevo(clave));
        Assert.Equal(HttpStatusCode.Conflict, (await editor.PostAsync("/api/admin/contenidos", Nuevo(clave))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await editor.PostAsync("/api/admin/contenidos", Nuevo("servicio-patente-comercial"))).StatusCode);
    }

    [Fact]
    public async Task Concurrencia_version_vieja_es_409_en_edicion_y_visibilidad_y_la_valida_incrementa()
    {
        using var editor = await Fase3.Ayudas.EditorAsync(fabrica);
        var c = await CrearAsync(editor, Nuevo(ClaveUnica()));
        var id = c.GetProperty("id").GetGuid();
        Assert.Equal(1, c.GetProperty("tokenConcurrencia").GetInt32());

        object Cambio(string titulo, int version) => new
        {
            categoria = (string?)null, titulo, texto = "nuevo", enlace = (string?)null, pendienteConfirmacion = true, orden = 3, visible = true,
            versionEsperada = version,
        };

        var ok = await editor.PutAsync($"/api/admin/contenidos/{id}", Cambio("Editado", 1));
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var editado = await ok.LeerAsync();
        Assert.Equal(2, editado.GetProperty("tokenConcurrencia").GetInt32());
        Assert.Equal("Editado", editado.GetProperty("titulo").GetString());

        Assert.Equal(HttpStatusCode.Conflict, (await editor.PutAsync($"/api/admin/contenidos/{id}", Cambio("Pisado", 1))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await editor.PostAsync($"/api/admin/contenidos/{id}/visibilidad", new { visible = false, versionEsperada = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await editor.PutAsync($"/api/admin/contenidos/{Guid.NewGuid()}", Cambio("x", 1))).StatusCode);

        var lista = await (await editor.GetAsync("/api/admin/contenidos?grupo=servicio")).LeerAsync();
        Assert.Equal("Editado", lista.EnumerateArray().Single(e => e.GetProperty("id").GetGuid() == id).GetProperty("titulo").GetString());
    }

    [Fact]
    public async Task Ocultar_saca_del_publico_pero_sigue_en_el_panel_y_mostrar_lo_devuelve()
    {
        using var editor = await Fase3.Ayudas.EditorAsync(fabrica);
        var c = await CrearAsync(editor, Nuevo(ClaveUnica(), grupo: "ciudad"));
        var id = c.GetProperty("id").GetGuid();
        using var anonimo = new ClienteApi(fabrica);
        Assert.Contains(c.GetProperty("clave").GetString(), await ClavesPublicasAsync(anonimo, "ciudad"));

        var oculto = await editor.PostAsync($"/api/admin/contenidos/{id}/visibilidad", new { visible = false, versionEsperada = 1 });
        Assert.Equal(HttpStatusCode.OK, oculto.StatusCode);
        var dto = await oculto.LeerAsync();
        Assert.False(dto.GetProperty("visible").GetBoolean());
        Assert.DoesNotContain(c.GetProperty("clave").GetString(), await ClavesPublicasAsync(anonimo, "ciudad"));
        var panel = await (await editor.GetAsync("/api/admin/contenidos?grupo=ciudad")).LeerAsync();
        Assert.Contains(panel.EnumerateArray(), e => e.GetProperty("id").GetGuid() == id && !e.GetProperty("visible").GetBoolean());

        var visible = await editor.PostAsync($"/api/admin/contenidos/{id}/visibilidad",
            new { visible = true, versionEsperada = dto.GetProperty("tokenConcurrencia").GetInt32() });
        Assert.Equal(HttpStatusCode.OK, visible.StatusCode);
        Assert.Contains(c.GetProperty("clave").GetString(), await ClavesPublicasAsync(anonimo, "ciudad"));
    }

    [Fact]
    public async Task No_existe_borrado_fisico()
    {
        using var editor = await Fase3.Ayudas.EditorAsync(fabrica);
        var c = await CrearAsync(editor, Nuevo(ClaveUnica()));
        using var http = fabrica.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var r = await http.DeleteAsync($"/api/admin/contenidos/{c.GetProperty("id").GetGuid()}");
        Assert.True(r.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed or HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Las_acciones_quedan_auditadas_sin_el_texto_completo()
    {
        using var editor = await Fase3.Ayudas.EditorAsync(fabrica);
        var clave = ClaveUnica();
        var c = await CrearAsync(editor, Nuevo(clave));
        await editor.PostAsync($"/api/admin/contenidos/{c.GetProperty("id").GetGuid()}/visibilidad", new { visible = false, versionEsperada = 1 });
        await using var cn = new Npgsql.NpgsqlConnection(fabrica.CadenaConexion);
        await cn.OpenAsync();
        await using var cmd = new Npgsql.NpgsqlCommand(
            "SELECT count(*) FROM auditoria_eventos WHERE accion IN ('contenidos.creado','contenidos.visibilidad')", cn);
        Assert.True((long)(await cmd.ExecuteScalarAsync())! >= 2);
        await using var det = new Npgsql.NpgsqlCommand(
            "SELECT count(*) FROM auditoria_eventos WHERE accion LIKE 'contenidos.%' AND detalle LIKE '%Texto de prueba%'", cn);
        Assert.Equal(0L, (long)(await det.ExecuteScalarAsync())!);
    }

    private static async Task<JsonElement> CrearAsync(ClienteApi c, object cuerpo)
    {
        var r = await c.PostAsync("/api/admin/contenidos", cuerpo);
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return await r.LeerAsync();
    }

    private static async Task<string[]> ClavesPublicasAsync(ClienteApi c, string grupo) =>
        (await (await c.GetAsync("/api/publico/contenidos?grupo=" + grupo)).LeerAsync())
            .EnumerateArray().Select(e => e.GetProperty("clave").GetString()!).ToArray();
}
