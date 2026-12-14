using System.Net;
using TransparenciaPuertoAdela.Contracts.Seguridad;

namespace TransparenciaPuertoAdela.IntegrationTests;

public class MfaTests(PortalFactory fabrica) : IClassFixture<PortalFactory>
{
    [Theory]
    [InlineData(Roles.AdministradorInstitucional)]
    [InlineData(Roles.SuperadministradorTecnico)]
    public async Task Rol_administrativo_sin_mfa_inicia_sesion_limitada_hasta_activar_mfa(string rol)
    {
        var (email, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, rol);
        using var c = new ClienteApi(fabrica);

        var login = await c.LoginAsync(email, PortalFactory.PasswordUsuarios);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var j = await login.LeerAsync();
        Assert.True(j.GetProperty("requiereConfigurarMfa").GetBoolean());
        Assert.False(j.GetProperty("requiereMfa").GetBoolean());

        // Sin MFA: ningun permiso, ni siquiera users.manage / audit.view.
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/admin/usuarios")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/auditoria")).StatusCode);

        var me = await (await c.GetAsync("/api/auth/me")).LeerAsync();
        Assert.Empty(me.GetProperty("permisos").EnumerateArray());
        Assert.False(me.GetProperty("mfaHabilitado").GetBoolean());
    }

    [Fact]
    public async Task Flujo_completo_configurar_activar_y_login_con_codigo()
    {
        var (email, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.AdministradorInstitucional);
        using var c = new ClienteApi(fabrica);
        await c.LoginAsync(email, PortalFactory.PasswordUsuarios);

        var cfg = await c.PostAsync("/api/auth/mfa/configurar");
        Assert.Equal(HttpStatusCode.OK, cfg.StatusCode);
        var j = await cfg.LeerAsync();
        var clave = j.GetProperty("claveCompartida").GetString()!;
        Assert.StartsWith("otpauth://totp/", j.GetProperty("uriAutenticador").GetString());
        Assert.Contains(clave, j.GetProperty("uriAutenticador").GetString());

        // La sesion sigue viva tras configurar (se reemite la cookie).
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/auth/me")).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsync("/api/auth/mfa/activar", new { codigo = "000000" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsync("/api/auth/mfa/activar", new { codigo = "" })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await c.PostAsync("/api/auth/mfa/activar", new { codigo = Totp.Generar(clave) })).StatusCode);

        // Con MFA activo la misma sesion obtiene permisos.
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/admin/usuarios")).StatusCode);
        var me = await (await c.GetAsync("/api/auth/me")).LeerAsync();
        Assert.True(me.GetProperty("mfaHabilitado").GetBoolean());
        Assert.Contains(Permisos.UsersManage, me.GetProperty("permisos").EnumerateArray().Select(x => x.GetString()));

        // Reconfigurar con MFA activo no esta permitido.
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsync("/api/auth/mfa/configurar")).StatusCode);

        await c.PostAsync("/api/auth/logout");
        using var c2 = new ClienteApi(fabrica);
        var sinCodigo = await c2.LoginAsync(email, PortalFactory.PasswordUsuarios);
        Assert.Equal(HttpStatusCode.OK, sinCodigo.StatusCode);
        var s = await sinCodigo.LeerAsync();
        Assert.True(s.GetProperty("requiereMfa").GetBoolean());
        Assert.Equal(JsonValueKindNull, s.GetProperty("usuario").ValueKind);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c2.GetAsync("/api/auth/me")).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await c2.LoginAsync(email, PortalFactory.PasswordUsuarios, "123456")).StatusCode);
        var ok = await c2.LoginAsync(email, PortalFactory.PasswordUsuarios, Totp.Generar(clave));
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c2.GetAsync("/api/admin/usuarios")).StatusCode);
    }

    private const System.Text.Json.JsonValueKind JsonValueKindNull = System.Text.Json.JsonValueKind.Null;

    [Fact]
    public async Task Rol_no_administrativo_no_requiere_configurar_mfa()
    {
        var (email, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.EditorPublicador);
        using var c = new ClienteApi(fabrica);
        var j = await (await c.LoginAsync(email, PortalFactory.PasswordUsuarios)).LeerAsync();
        Assert.False(j.GetProperty("requiereConfigurarMfa").GetBoolean());
    }

    [Fact]
    public async Task Endpoints_mfa_exigen_sesion()
    {
        using var c = new ClienteApi(fabrica);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.PostAsync("/api/auth/mfa/configurar")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.PostAsync("/api/auth/mfa/activar", new { codigo = "123456" })).StatusCode);
    }

    [Fact]
    public async Task Superadmin_sembrado_debe_configurar_mfa_en_el_primer_login()
    {
        using var c = new ClienteApi(fabrica);
        var r = await c.LoginAsync(PortalFactory.AdminEmail, PortalFactory.AdminPassword);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await r.LeerAsync();
        Assert.True(j.GetProperty("requiereConfigurarMfa").GetBoolean());
        Assert.Equal(Roles.SuperadministradorTecnico, j.GetProperty("usuario").GetProperty("roles")[0].GetString());
    }
}
