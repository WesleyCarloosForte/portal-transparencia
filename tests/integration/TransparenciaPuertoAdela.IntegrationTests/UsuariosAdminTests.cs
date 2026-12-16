using System.Net;
using TransparenciaPuertoAdela.Contracts.Seguridad;

namespace TransparenciaPuertoAdela.IntegrationTests;

public class UsuariosAdminTests(PortalFactory fabrica) : IClassFixture<PortalFactory>
{
    private async Task<ClienteApi> AdministradorAsync()
    {
        var (email, clave) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.AdministradorInstitucional, activarMfa: true);
        return await SembradoPrueba.IniciarSesionAsync(fabrica, email, clave);
    }

    [Fact]
    public async Task Admin_crea_usuario_que_luego_puede_iniciar_sesion_y_queda_auditado()
    {
        using var admin = await AdministradorAsync();
        var email = $"nuevo-{Guid.NewGuid():N}@test.local";
        var r = await admin.PostAsync("/api/admin/usuarios", new
        {
            email,
            nombre = "Nuevo Editor",
            password = "una-contrasena-larga-1",
            roles = new[] { Roles.EditorPublicador },
        });

        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var j = await r.LeerAsync();
        Assert.Equal(email, j.GetProperty("email").GetString());
        Assert.Equal(Roles.EditorPublicador, j.GetProperty("roles")[0].GetString());
        Assert.False(j.TryGetProperty("password", out _));

        using var nuevo = new ClienteApi(fabrica);
        Assert.Equal(HttpStatusCode.OK, (await nuevo.LoginAsync(email, "una-contrasena-larga-1")).StatusCode);

        var creado = await BaseDatosPrueba.EscalarAsync(fabrica.CadenaConexion,
            "SELECT count(*) FROM auditoria_eventos WHERE accion = 'usuarios.creado' AND entidad_id = '"
            + j.GetProperty("id").GetString() + "'");
        Assert.Equal(1L, creado);
    }

    [Fact]
    public async Task Email_duplicado_es_409_con_cualquier_capitalizacion()
    {
        using var admin = await AdministradorAsync();
        var email = $"dup-{Guid.NewGuid():N}@test.local";
        var cuerpo = new { email, nombre = "D", password = "una-contrasena-larga-1", roles = new[] { Roles.AuditorUta } };
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsync("/api/admin/usuarios", cuerpo)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsync("/api/admin/usuarios", cuerpo with { email = email.ToUpperInvariant() })).StatusCode);
    }

    [Theory]
    [InlineData("corta")]
    [InlineData("aaaaaaaaaaaaaaaaaaaa")]
    public async Task Password_que_incumple_la_politica_es_400(string password)
    {
        using var admin = await AdministradorAsync();
        var r = await admin.PostAsync("/api/admin/usuarios", new
        {
            email = $"pw-{Guid.NewGuid():N}@test.local",
            nombre = "P",
            password,
            roles = new[] { Roles.AuditorUta },
        });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.True((await r.LeerAsync()).GetProperty("errors").TryGetProperty("password", out _));
    }

    [Fact]
    public async Task Datos_invalidos_y_roles_desconocidos_son_400()
    {
        using var admin = await AdministradorAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/admin/usuarios",
            new { email = "no-es-email", nombre = "", password = "una-contrasena-larga-1", roles = Array.Empty<string>() })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/admin/usuarios",
            new { email = $"r-{Guid.NewGuid():N}@test.local", nombre = "R", password = "una-contrasena-larga-1", roles = new[] { "rol_inventado" } })).StatusCode);
    }

    [Fact]
    public async Task Administrador_institucional_no_puede_crear_superadministrador()
    {
        using var admin = await AdministradorAsync();
        var r = await admin.PostAsync("/api/admin/usuarios", new
        {
            email = $"su-{Guid.NewGuid():N}@test.local",
            nombre = "S",
            password = "una-contrasena-larga-1",
            roles = new[] { Roles.SuperadministradorTecnico },
        });
        Assert.Equal(HttpStatusCode.Forbidden, r.StatusCode);
        var rechazos = await BaseDatosPrueba.EscalarAsync(fabrica.CadenaConexion,
            "SELECT count(*) FROM auditoria_eventos WHERE accion = 'usuarios.creacion_rechazada'");
        Assert.True((long)rechazos! >= 1);
    }

    [Fact]
    public async Task Superadministrador_si_puede_crear_superadministrador()
    {
        var (email, clave) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.SuperadministradorTecnico, activarMfa: true);
        using var su = await SembradoPrueba.IniciarSesionAsync(fabrica, email, clave);
        var r = await su.PostAsync("/api/admin/usuarios", new
        {
            email = $"su2-{Guid.NewGuid():N}@test.local",
            nombre = "S2",
            password = "una-contrasena-larga-1",
            roles = new[] { Roles.SuperadministradorTecnico },
        });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
    }

    [Fact]
    public async Task Usuario_creado_con_rol_administrativo_debe_configurar_mfa()
    {
        using var admin = await AdministradorAsync();
        var email = $"adm-{Guid.NewGuid():N}@test.local";
        Assert.Equal(HttpStatusCode.Created, (await admin.PostAsync("/api/admin/usuarios", new
        {
            email, nombre = "A", password = "una-contrasena-larga-1", roles = new[] { Roles.AdministradorInstitucional },
        })).StatusCode);

        using var nuevo = new ClienteApi(fabrica);
        var j = await (await nuevo.LoginAsync(email, "una-contrasena-larga-1")).LeerAsync();
        Assert.True(j.GetProperty("requiereConfigurarMfa").GetBoolean());
    }
}
