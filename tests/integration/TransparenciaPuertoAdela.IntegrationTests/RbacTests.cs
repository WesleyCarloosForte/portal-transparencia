using System.Net;
using TransparenciaPuertoAdela.Contracts.Seguridad;

namespace TransparenciaPuertoAdela.IntegrationTests;

public class RbacTests(PortalFactory fabrica) : IClassFixture<PortalFactory>
{
    [Theory]
    [InlineData("/api/admin/usuarios")]
    [InlineData("/api/auditoria")]
    public async Task Anonimo_recibe_401_en_endpoints_protegidos(string url)
    {
        using var c = new ClienteApi(fabrica);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync(url)).StatusCode);
    }

    [Theory]
    [InlineData(Roles.EditorPublicador, "/api/admin/usuarios")]
    [InlineData(Roles.EditorPublicador, "/api/auditoria")]
    [InlineData(Roles.ResponsableArea, "/api/admin/usuarios")]
    [InlineData(Roles.ResponsableArea, "/api/auditoria")]
    [InlineData(Roles.AuditorUta, "/api/admin/usuarios")]
    public async Task Rol_sin_el_permiso_recibe_403(string rol, string url)
    {
        var (email, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, rol);
        using var c = await SembradoPrueba.IniciarSesionAsync(fabrica, email);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Editor_sin_users_manage_no_puede_crear_usuarios()
    {
        var (email, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.EditorPublicador);
        using var c = await SembradoPrueba.IniciarSesionAsync(fabrica, email);
        var r = await c.PostAsync("/api/admin/usuarios", new
        {
            email = "x@test.local",
            nombre = "X",
            password = PortalFactory.PasswordUsuarios,
            roles = new[] { Roles.AuditorUta },
        });
        Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode);
    }

    [Fact]
    public async Task Auditor_ve_la_auditoria()
    {
        var (email, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.AuditorUta);
        using var c = await SembradoPrueba.IniciarSesionAsync(fabrica, email);
        var r = await c.GetAsync("/api/auditoria");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await r.LeerAsync();
        Assert.True(j.GetProperty("total").GetInt32() >= 1);
    }

    [Fact]
    public async Task Administrador_con_mfa_lista_usuarios_paginados()
    {
        var (email, clave) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.AdministradorInstitucional, activarMfa: true);
        using var c = await SembradoPrueba.IniciarSesionAsync(fabrica, email, clave);
        var r = await c.GetAsync("/api/admin/usuarios?pagina=1&tamano=2");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await r.LeerAsync();
        Assert.Equal(1, j.GetProperty("pagina").GetInt32());
        Assert.Equal(2, j.GetProperty("tamano").GetInt32());
        Assert.True(j.GetProperty("items").GetArrayLength() <= 2);
        Assert.True(j.GetProperty("total").GetInt32() >= 1);
        var primero = j.GetProperty("items")[0];
        Assert.False(primero.TryGetProperty("passwordHash", out _));
        Assert.False(primero.TryGetProperty("securityStamp", out _));
    }

    [Theory]
    [InlineData("pagina=0")]
    [InlineData("tamano=0")]
    [InlineData("tamano=101")]
    public async Task Paginacion_invalida_es_400(string consulta)
    {
        var (email, clave) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.AdministradorInstitucional, activarMfa: true);
        using var c = await SembradoPrueba.IniciarSesionAsync(fabrica, email, clave);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync("/api/admin/usuarios?" + consulta)).StatusCode);
    }
}
