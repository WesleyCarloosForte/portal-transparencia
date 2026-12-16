using System.Net;
using System.Net.Http.Json;
using TransparenciaPuertoAdela.Contracts.Seguridad;

namespace TransparenciaPuertoAdela.IntegrationTests;

public class CsrfTests(PortalFactory fabrica) : IClassFixture<PortalFactory>
{
    [Fact]
    public async Task Login_sin_token_csrf_es_400()
    {
        using var c = new ClienteApi(fabrica);
        var r = await c.PostAsync("/api/auth/login", new { email = "a@b.c", password = "x" }, conCsrf: false);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Contains("CSRF", (await r.LeerAsync()).GetProperty("title").GetString());
    }

    [Fact]
    public async Task Mutacion_autenticada_sin_header_csrf_es_rechazada()
    {
        var (email, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.AuditorUta);
        using var c = await SembradoPrueba.IniciarSesionAsync(fabrica, email);
        var r = await c.PostAsync("/api/auth/logout", conCsrf: false);
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        // La sesion sigue viva: el logout no se ejecuto.
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task Token_csrf_falso_es_rechazado()
    {
        using var http = fabrica.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        await http.GetAsync("/api/auth/csrf");
        using var req = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new { email = "a@b.c", password = "x" }),
        };
        req.Headers.Add("X-XSRF-TOKEN", "token-falso");
        Assert.Equal(HttpStatusCode.BadRequest, (await http.SendAsync(req)).StatusCode);
    }

    [Fact]
    public async Task Metodos_seguros_no_exigen_csrf()
    {
        using var c = new ClienteApi(fabrica);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/health")).StatusCode);
    }

    [Fact]
    public async Task Anonimo_en_mutacion_protegida_recibe_401_antes_que_csrf()
    {
        using var c = new ClienteApi(fabrica);
        var r = await c.PostAsync("/api/admin/usuarios", new { }, conCsrf: false);
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }

    [Fact]
    public async Task Token_obtenido_antes_del_login_sirve_tras_el_login_porque_se_reemite()
    {
        var (email, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.AuditorUta);
        using var c = new ClienteApi(fabrica);
        await c.GetAsync("/api/auth/csrf");
        Assert.Equal(HttpStatusCode.OK, (await c.LoginAsync(email, PortalFactory.PasswordUsuarios)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await c.PostAsync("/api/auth/logout")).StatusCode);
    }
}
