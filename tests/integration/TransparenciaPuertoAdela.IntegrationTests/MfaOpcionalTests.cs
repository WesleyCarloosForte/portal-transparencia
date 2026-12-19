using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TransparenciaPuertoAdela.Contracts.Seguridad;
using TransparenciaPuertoAdela.Security.Identidad;

namespace TransparenciaPuertoAdela.IntegrationTests;

/// <summary>Seguridad:MfaObligatorio. Por defecto true; false es una excepcion solo para entorno local.</summary>
public class MfaOpcionalTests
{
    private static PortalFactory SinMfa() =>
        PortalFactory.Con(ajustes: new Dictionary<string, string> { ["Seguridad:MfaObligatorio"] = "false" }, entorno: "Development");

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    [InlineData("Testing")]
    public void Con_false_fuera_de_un_entorno_local_la_API_no_arranca(string entorno)
    {
        using var fabrica = PortalFactory.Con(
            ajustes: new Dictionary<string, string> { ["Seguridad:MfaObligatorio"] = "false" }, entorno: entorno);
        var ex = Assert.ThrowsAny<Exception>(() => fabrica.CreateClient());
        Assert.Contains("MfaObligatorio", ex.ToString());
    }

    [Fact]
    public void Con_false_en_Development_arranca()
    {
        using var fabrica = SinMfa();
        using var cliente = fabrica.CreateClient();
        Assert.False(fabrica.Services.GetRequiredService<IOptions<OpcionesSeguridad>>().Value.MfaObligatorio);
    }

    [Fact]
    public async Task Por_defecto_MFA_es_obligatorio_y_pide_codigo_a_quien_lo_tiene_activo()
    {
        using var fabrica = new PortalFactory();
        Assert.True(fabrica.Services.GetRequiredService<IOptions<OpcionesSeguridad>>().Value.MfaObligatorio);
        var (email, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.AdministradorInstitucional, activarMfa: true);
        using var c = new ClienteApi(fabrica);

        var j = await (await c.LoginAsync(email, PortalFactory.PasswordUsuarios)).LeerAsync();
        Assert.True(j.GetProperty("requiereMfa").GetBoolean());
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Con_false_entra_solo_con_password_y_administra_sin_tocar_two_factor()
    {
        using var fabrica = SinMfa();
        var (conMfa, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.AdministradorInstitucional, activarMfa: true);
        var (sinMfa, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.AdministradorInstitucional);

        foreach (var email in new[] { conMfa, sinMfa })
        {
            using var c = new ClienteApi(fabrica);
            var j = await (await c.LoginAsync(email, PortalFactory.PasswordUsuarios)).LeerAsync();
            Assert.False(j.GetProperty("requiereMfa").GetBoolean());
            Assert.False(j.GetProperty("requiereConfigurarMfa").GetBoolean());
            Assert.Equal(email, j.GetProperty("usuario").GetProperty("email").GetString());
            Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/admin/usuarios")).StatusCode);
            var me = await (await c.GetAsync("/api/auth/me")).LeerAsync();
            Assert.Contains(Permisos.UsersManage, me.GetProperty("permisos").EnumerateArray().Select(x => x.GetString()));
        }

        // two_factor_enabled queda exactamente como estaba.
        Assert.True((bool)(await BaseDatosPrueba.EscalarAsync(fabrica.CadenaConexion,
            $"SELECT two_factor_enabled FROM usuarios WHERE email = '{conMfa}'"))!);
        Assert.False((bool)(await BaseDatosPrueba.EscalarAsync(fabrica.CadenaConexion,
            $"SELECT two_factor_enabled FROM usuarios WHERE email = '{sinMfa}'"))!);

        // La auditoria deja constancia de que el login fue sin MFA.
        var detalle = (string)(await BaseDatosPrueba.EscalarAsync(fabrica.CadenaConexion,
            $"SELECT detalle FROM auditoria_eventos WHERE actor_email = '{conMfa}' ORDER BY id DESC LIMIT 1"))!;
        Assert.Contains("sin_mfa", detalle);
    }

    [Fact]
    public async Task Con_false_password_erroneo_falla_bloquea_y_sin_permisos_sigue_403()
    {
        using var fabrica = SinMfa();
        var (admin, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.AdministradorInstitucional);
        var (editor, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.EditorPublicador);
        using var c = new ClienteApi(fabrica);

        for (var i = 1; i <= 4; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await c.LoginAsync(admin, "incorrecta-numero-" + i)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.Locked, (await c.LoginAsync(admin, "incorrecta-numero-5")).StatusCode);
        Assert.Equal(HttpStatusCode.Locked, (await c.LoginAsync(admin, PortalFactory.PasswordUsuarios)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.LoginAsync("nadie@test.local", "cualquiera-12345")).StatusCode);

        using var ce = new ClienteApi(fabrica);
        Assert.Equal(HttpStatusCode.OK, (await ce.LoginAsync(editor, PortalFactory.PasswordUsuarios)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ce.GetAsync("/api/admin/usuarios")).StatusCode);
    }

    [Fact]
    public async Task Volver_a_true_invalida_el_acceso_administrativo_de_sesiones_iniciadas_sin_MFA()
    {
        using var fabrica = SinMfa();
        var (email, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.AdministradorInstitucional, activarMfa: true);
        using var c = new ClienteApi(fabrica);
        await c.LoginAsync(email, PortalFactory.PasswordUsuarios);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/admin/usuarios")).StatusCode);

        // Simula el reinicio con MfaObligatorio=true sobre la misma BD y las mismas claves de cookie.
        fabrica.Services.GetRequiredService<IOptions<OpcionesSeguridad>>().Value.MfaObligatorio = true;

        Assert.NotEqual(HttpStatusCode.OK, (await c.GetAsync("/api/admin/usuarios")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/auth/me")).StatusCode);

        // Y el login vuelve a exigir el codigo.
        using var nuevo = new ClienteApi(fabrica);
        var j = await (await nuevo.LoginAsync(email, PortalFactory.PasswordUsuarios)).LeerAsync();
        Assert.True(j.GetProperty("requiereMfa").GetBoolean());
    }
}
