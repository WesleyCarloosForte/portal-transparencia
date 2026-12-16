using System.Net;
using TransparenciaPuertoAdela.IntegrationTests;

namespace TransparenciaPuertoAdela.RegressionTests;

public class SeparacionTresCookiesSeguridadRegressionTests(PortalFactory fabrica) : IClassFixture<PortalFactory>
{
    [Fact]
    public async Task Csrf_y_login_emiten_tres_cookies_con_atributos_correctos_y_logout_invalida_sesion()
    {
        using var c = new ClienteApi(fabrica);

        var csrfResp = await c.GetAsync("/api/auth/csrf");
        Assert.Equal(HttpStatusCode.NoContent, csrfResp.StatusCode);
        var csrfCookies = csrfResp.Headers.GetValues("Set-Cookie").ToList();

        var portalAf = Assert.Single(csrfCookies, x => x.StartsWith("portal.af=", StringComparison.Ordinal));
        Assert.Contains("httponly", portalAf, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", portalAf, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", portalAf, StringComparison.OrdinalIgnoreCase);

        var xsrfToken = Assert.Single(csrfCookies, x => x.StartsWith("XSRF-TOKEN=", StringComparison.Ordinal));
        Assert.DoesNotContain("httponly", xsrfToken, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", xsrfToken, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", xsrfToken, StringComparison.OrdinalIgnoreCase);

        var loginResp = await c.LoginAsync(PortalFactory.AdminEmail, PortalFactory.AdminPassword);
        Assert.Equal(HttpStatusCode.OK, loginResp.StatusCode);
        var loginCookies = loginResp.Headers.GetValues("Set-Cookie").ToList();

        var portalSid = Assert.Single(loginCookies, x => x.StartsWith("portal.sid=", StringComparison.Ordinal));
        Assert.Contains("httponly", portalSid, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", portalSid, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", portalSid, StringComparison.OrdinalIgnoreCase);

        var meAntes = await c.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, meAntes.StatusCode);

        var logoutResp = await c.PostAsync("/api/auth/logout");
        Assert.Equal(HttpStatusCode.NoContent, logoutResp.StatusCode);

        var meDespues = await c.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, meDespues.StatusCode);
    }
}
