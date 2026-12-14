using System.Net;
using TransparenciaPuertoAdela.Contracts.Seguridad;

namespace TransparenciaPuertoAdela.IntegrationTests;

public class AutenticacionTests(PortalFactory fabrica) : IClassFixture<PortalFactory>
{
    [Fact]
    public async Task Health_es_anonimo_y_confirma_la_base_de_datos()
    {
        using var c = new ClienteApi(fabrica);
        var r = await c.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await r.LeerAsync();
        Assert.Equal("ok", j.GetProperty("estado").GetString());
        Assert.Equal("ok", j.GetProperty("baseDatos").GetString());
    }

    [Fact]
    public async Task Csrf_entrega_cookie_XSRF_TOKEN_legible_y_sin_contenido()
    {
        using var http = fabrica.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        var r = await http.GetAsync("/api/auth/csrf");
        Assert.Equal(HttpStatusCode.NoContent, r.StatusCode);
        var cookies = r.Headers.GetValues("Set-Cookie").ToList();
        var xsrf = Assert.Single(cookies, c => c.StartsWith("XSRF-TOKEN=", StringComparison.Ordinal));
        Assert.DoesNotContain("httponly", xsrf, StringComparison.OrdinalIgnoreCase); // la SPA debe poder leerla
        Assert.Contains("secure", xsrf, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", xsrf, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(cookies, c => c.StartsWith("portal.af=", StringComparison.Ordinal)
                                      && c.Contains("httponly", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Login_ok_emite_cookie_de_sesion_HttpOnly_Secure_SameSite_Strict()
    {
        var (email, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.EditorPublicador);
        using var c = new ClienteApi(fabrica);
        var r = await c.LoginAsync(email, PortalFactory.PasswordUsuarios);

        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await r.LeerAsync();
        Assert.False(j.GetProperty("requiereMfa").GetBoolean());
        Assert.False(j.GetProperty("requiereConfigurarMfa").GetBoolean());
        Assert.Equal(email, j.GetProperty("usuario").GetProperty("email").GetString());

        var sesion = Assert.Single(r.Headers.GetValues("Set-Cookie"), v => v.StartsWith("portal.sid=", StringComparison.Ordinal));
        Assert.Contains("httponly", sesion, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", sesion, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", sesion, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Me_devuelve_roles_y_permisos_del_mapa()
    {
        var (email, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.EditorPublicador);
        using var c = await SembradoPrueba.IniciarSesionAsync(fabrica, email);

        var r = await c.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var j = await r.LeerAsync();
        Assert.Equal(email, j.GetProperty("email").GetString());
        Assert.Equal(Roles.EditorPublicador, j.GetProperty("roles")[0].GetString());
        var permisos = j.GetProperty("permisos").EnumerateArray().Select(x => x.GetString()).ToList();
        Assert.Contains(Permisos.PublicationsWrite, permisos);
        Assert.DoesNotContain(Permisos.UsersManage, permisos);
        Assert.False(j.GetProperty("mfaHabilitado").GetBoolean());
    }

    [Fact]
    public async Task Me_sin_sesion_es_401()
    {
        using var c = new ClienteApi(fabrica);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Login_con_password_incorrecto_es_401_y_no_crea_sesion()
    {
        var (email, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.EditorPublicador);
        using var c = new ClienteApi(fabrica);
        var r = await c.LoginAsync(email, "password-incorrecto-123");
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
        Assert.Equal("application/problem+json", r.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Login_con_usuario_inexistente_es_401_igual_que_password_incorrecto()
    {
        using var c = new ClienteApi(fabrica);
        var r = await c.LoginAsync("no-existe@test.local", "password-incorrecto-123");
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }

    [Fact]
    public async Task Login_sin_datos_es_400()
    {
        using var c = new ClienteApi(fabrica);
        var r = await c.PostAsync("/api/auth/login", new { email = "", password = "" });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task Logout_cierra_la_sesion()
    {
        var (email, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.AuditorUta);
        using var c = await SembradoPrueba.IniciarSesionAsync(fabrica, email);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/auth/me")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await c.PostAsync("/api/auth/logout")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Logout_anonimo_es_401()
    {
        using var c = new ClienteApi(fabrica);
        Assert.Equal(HttpStatusCode.Unauthorized, (await c.PostAsync("/api/auth/logout")).StatusCode);
    }

    [Fact]
    public async Task Respuestas_de_la_api_llevan_cabeceras_de_seguridad_y_no_se_cachean()
    {
        using var c = new ClienteApi(fabrica);
        var r = await c.GetAsync("/api/health");
        Assert.Equal("nosniff", r.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", r.Headers.GetValues("X-Frame-Options").Single());
        Assert.Contains("no-store", r.Headers.CacheControl?.ToString());
    }
}
