using System.Net;
using TransparenciaPuertoAdela.Contracts.Seguridad;

namespace TransparenciaPuertoAdela.IntegrationTests;

public class BloqueoCuentaTests(PortalFactory fabrica) : IClassFixture<PortalFactory>
{
    [Fact]
    public async Task Cinco_fallos_bloquean_la_cuenta_con_423_aun_con_password_correcto()
    {
        var (email, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.EditorPublicador);
        using var c = new ClienteApi(fabrica);

        for (var i = 1; i <= 4; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await c.LoginAsync(email, "incorrecta-numero-" + i)).StatusCode);
        }

        Assert.Equal(HttpStatusCode.Locked, (await c.LoginAsync(email, "incorrecta-numero-5")).StatusCode);
        Assert.Equal(HttpStatusCode.Locked, (await c.LoginAsync(email, PortalFactory.PasswordUsuarios)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/auth/me")).StatusCode);

        var fin = await BaseDatosPrueba.EscalarAsync(fabrica.CadenaConexion,
            $"SELECT lockout_end - now() FROM usuarios WHERE email = '{email}'");
        var restante = (TimeSpan)fin!;
        Assert.InRange(restante, TimeSpan.FromMinutes(14), TimeSpan.FromMinutes(15.1));
    }

    [Fact]
    public async Task Un_login_exitoso_reinicia_el_contador_de_fallos()
    {
        var (email, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.EditorPublicador);
        using var c = new ClienteApi(fabrica);
        for (var i = 0; i < 4; i++)
        {
            await c.LoginAsync(email, "incorrecta-xxxxxxx-" + i);
        }

        Assert.Equal(HttpStatusCode.OK, (await c.LoginAsync(email, PortalFactory.PasswordUsuarios)).StatusCode);
        for (var i = 0; i < 4; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await c.LoginAsync(email, "incorrecta-yyyyyyy-" + i)).StatusCode);
        }
    }

    [Fact]
    public async Task Codigo_mfa_incorrecto_cuenta_para_el_bloqueo()
    {
        var (email, clave) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.AdministradorInstitucional, activarMfa: true);
        using var c = new ClienteApi(fabrica);
        for (var i = 0; i < 4; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await c.LoginAsync(email, PortalFactory.PasswordUsuarios, "000000")).StatusCode);
        }

        Assert.Equal(HttpStatusCode.Locked, (await c.LoginAsync(email, PortalFactory.PasswordUsuarios, "000000")).StatusCode);
        Assert.Equal(HttpStatusCode.Locked, (await c.LoginAsync(email, PortalFactory.PasswordUsuarios, Totp.Generar(clave!))).StatusCode);
    }
}
