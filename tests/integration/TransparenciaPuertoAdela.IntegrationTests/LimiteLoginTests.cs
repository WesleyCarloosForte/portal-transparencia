using System.Net;

namespace TransparenciaPuertoAdela.IntegrationTests;

public class LimiteLoginTests
{
    [Fact]
    public async Task Login_aplica_rate_limit_y_responde_429()
    {
        using var fabrica = PortalFactory.Con(limiteLogin: 3);
        using var c = new ClienteApi(fabrica);
        await c.GetAsync("/api/auth/csrf");

        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await c.LoginAsync("nadie@test.local", "clave-incorrecta-123")).StatusCode);
        }

        var r = await c.LoginAsync("nadie@test.local", "clave-incorrecta-123");
        Assert.Equal(HttpStatusCode.TooManyRequests, r.StatusCode);
        Assert.True(r.Headers.Contains("Retry-After"));

        // El limite solo aplica al login.
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/health")).StatusCode);
    }
}
