using System.Net;
using TransparenciaPuertoAdela.Contracts.Seguridad;

namespace TransparenciaPuertoAdela.IntegrationTests;

public class AuditoriaTests(PortalFactory fabrica) : IClassFixture<PortalFactory>
{
    private async Task<ClienteApi> AuditorAsync()
    {
        var (email, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.AuditorUta);
        return await SembradoPrueba.IniciarSesionAsync(fabrica, email);
    }

    [Fact]
    public async Task Login_ok_y_login_fallido_quedan_auditados_sin_secretos()
    {
        var (email, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.EditorPublicador);
        const string passwordMala = "clave-erronea-secreta-99";
        using var c = new ClienteApi(fabrica);
        await c.LoginAsync(email, passwordMala);
        await c.LoginAsync(email, PortalFactory.PasswordUsuarios);

        using var auditor = await AuditorAsync();
        var r = await auditor.GetAsync($"/api/auditoria?actor={Uri.EscapeDataString(email)}&tamano=50");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var texto = await r.Content.ReadAsStringAsync();
        var j = System.Text.Json.JsonDocument.Parse(texto).RootElement;
        var acciones = j.GetProperty("items").EnumerateArray().Select(e => e.GetProperty("accion").GetString()).ToList();

        Assert.Contains("auth.login", acciones);
        Assert.Contains("auth.login_fallido", acciones);
        Assert.DoesNotContain(passwordMala, texto);
        Assert.DoesNotContain(PortalFactory.PasswordUsuarios, texto);

        var fallido = j.GetProperty("items").EnumerateArray().First(e => e.GetProperty("accion").GetString() == "auth.login_fallido");
        Assert.Equal("fallo", fallido.GetProperty("resultado").GetString());
        Assert.False(string.IsNullOrEmpty(fallido.GetProperty("ocurridoEnUtc").GetString()));
    }

    [Fact]
    public async Task Logout_y_bloqueo_quedan_auditados()
    {
        var (email, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.EditorPublicador);
        using var c = await SembradoPrueba.IniciarSesionAsync(fabrica, email);
        await c.PostAsync("/api/auth/logout");

        var (bloqueado, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.EditorPublicador);
        using var c2 = new ClienteApi(fabrica);
        for (var i = 0; i < 5; i++)
        {
            await c2.LoginAsync(bloqueado, "incorrecta-zzzzzzz-" + i);
        }

        using var auditor = await AuditorAsync();
        var lg = await (await auditor.GetAsync($"/api/auditoria?accion=auth.logout&actor={Uri.EscapeDataString(email)}")).LeerAsync();
        Assert.Equal(1, lg.GetProperty("total").GetInt32());
        var bl = await (await auditor.GetAsync($"/api/auditoria?accion=auth.login_bloqueado&actor={Uri.EscapeDataString(bloqueado)}")).LeerAsync();
        Assert.True(bl.GetProperty("total").GetInt32() >= 1);
    }

    [Fact]
    public async Task Filtros_y_paginacion_de_auditoria()
    {
        using var auditor = await AuditorAsync();
        var r = await (await auditor.GetAsync("/api/auditoria?pagina=1&tamano=1&resultado=ok")).LeerAsync();
        Assert.Equal(1, r.GetProperty("items").GetArrayLength());
        Assert.Equal("ok", r.GetProperty("items")[0].GetProperty("resultado").GetString());

        Assert.Equal(HttpStatusCode.BadRequest,
            (await auditor.GetAsync("/api/auditoria?desde=2026-12-31T00:00:00Z&hasta=2026-01-01T00:00:00Z")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await auditor.GetAsync("/api/auditoria?tamano=1000")).StatusCode);
    }

    [Fact]
    public async Task Eventos_vienen_del_mas_reciente_al_mas_antiguo()
    {
        using var auditor = await AuditorAsync();
        var j = await (await auditor.GetAsync("/api/auditoria?tamano=20")).LeerAsync();
        var fechas = j.GetProperty("items").EnumerateArray()
            .Select(e => e.GetProperty("ocurridoEnUtc").GetDateTimeOffset()).ToList();
        Assert.Equal(fechas.OrderByDescending(f => f).ToList(), fechas);
    }

    [Fact]
    public async Task Seed_del_superadmin_queda_auditado()
    {
        using var auditor = await AuditorAsync();
        var j = await (await auditor.GetAsync("/api/auditoria?accion=seed.superadmin_creado")).LeerAsync();
        Assert.Equal(1, j.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Filtro_desde_hasta_incluye_rango_excluye_fuera_y_ventana_futura_vacia()
    {
        var (email, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.EditorPublicador);
        using var c1 = new ClienteApi(fabrica);
        await c1.LoginAsync(email, "clave-erronea-antes-1");

        await Task.Delay(80);
        var desde = DateTimeOffset.UtcNow;
        await Task.Delay(20);

        using var c2 = new ClienteApi(fabrica);
        await c2.LoginAsync(email, PortalFactory.PasswordUsuarios);

        await Task.Delay(20);
        var hasta = DateTimeOffset.UtcNow;
        await Task.Delay(80);

        await c2.PostAsync("/api/auth/logout");

        using var auditor = await AuditorAsync();
        var urlRango = $"/api/auditoria?actor={Uri.EscapeDataString(email)}&desde={Uri.EscapeDataString(desde.ToString("O"))}&hasta={Uri.EscapeDataString(hasta.ToString("O"))}&tamano=50";
        var j = await (await auditor.GetAsync(urlRango)).LeerAsync();
        var acciones = j.GetProperty("items").EnumerateArray()
            .Select(e => e.GetProperty("accion").GetString())
            .ToList();

        Assert.Contains("auth.login", acciones);
        Assert.DoesNotContain("auth.login_fallido", acciones);
        Assert.DoesNotContain("auth.logout", acciones);

        var futuroDesde = DateTimeOffset.UtcNow.AddDays(1);
        var futuroHasta = DateTimeOffset.UtcNow.AddDays(2);
        var urlFuturo = $"/api/auditoria?desde={Uri.EscapeDataString(futuroDesde.ToString("O"))}&hasta={Uri.EscapeDataString(futuroHasta.ToString("O"))}";
        var jFuturo = await (await auditor.GetAsync(urlFuturo)).LeerAsync();
        Assert.Equal(0, jFuturo.GetProperty("total").GetInt32());
    }
}
