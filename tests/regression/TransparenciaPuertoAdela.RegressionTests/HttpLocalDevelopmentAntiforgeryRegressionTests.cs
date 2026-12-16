using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using TransparenciaPuertoAdela.IntegrationTests;

namespace TransparenciaPuertoAdela.RegressionTests;

public class HttpLocalDevelopmentAntiforgeryRegressionTests(PortalFactory fabrica) : IClassFixture<PortalFactory>
{
    [Fact]
    public async Task Development_sobre_http_local_devuelve_204_sin_error_500()
    {
        using var app = fabrica.WithWebHostBuilder(b => b.UseEnvironment("Development"));
        using var http = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("http://localhost"),
            HandleCookies = false,
            AllowAutoRedirect = false,
        });

        var resp = await http.GetAsync("/api/auth/csrf");
        Assert.Equal(HttpStatusCode.NoContent, resp.StatusCode);
    }
}
