using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using TransparenciaPuertoAdela.IntegrationTests;

namespace TransparenciaPuertoAdela.RegressionTests;

public class ForwardedProtoAntiforgeryProductionRegressionTests(PortalFactory fabrica) : IClassFixture<PortalFactory>
{
    [Fact]
    public async Task Production_con_X_Forwarded_Proto_https_emite_cookies_secure_y_sin_header_falla()
    {
        using var app = fabrica.WithWebHostBuilder(b =>
        {
            b.UseEnvironment("Production");
            b.UseSetting("ForwardedHeaders:Habilitar", "true");
        });

        using var http = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("http://localhost"),
            HandleCookies = false,
            AllowAutoRedirect = false,
        });

        using var reqHttps = new HttpRequestMessage(HttpMethod.Get, "/api/auth/csrf");
        reqHttps.Headers.Add("X-Forwarded-Proto", "https");
        var respHttps = await http.SendAsync(reqHttps);

        Assert.Equal(HttpStatusCode.NoContent, respHttps.StatusCode);
        var cookies = respHttps.Headers.GetValues("Set-Cookie").ToList();
        var portalAf = Assert.Single(cookies, c => c.StartsWith("portal.af=", StringComparison.Ordinal));
        var xsrf = Assert.Single(cookies, c => c.StartsWith("XSRF-TOKEN=", StringComparison.Ordinal));
        Assert.Contains("secure", portalAf, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", xsrf, StringComparison.OrdinalIgnoreCase);

        // Sin X-Forwarded-Proto: https sobre HTTP en Production, SecurePolicy.Always rechaza
        try
        {
            var respHttp = await http.GetAsync("/api/auth/csrf");
            Assert.NotEqual(HttpStatusCode.NoContent, respHttp.StatusCode);
        }
        catch (InvalidOperationException)
        {
            // Esperado en TestServer cuando Antiforgery lanza InvalidOperationException por SecurePolicy.Always
        }
    }
}
