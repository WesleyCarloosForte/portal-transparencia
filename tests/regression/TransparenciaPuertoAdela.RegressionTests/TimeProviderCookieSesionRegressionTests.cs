using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TransparenciaPuertoAdela.IntegrationTests;

namespace TransparenciaPuertoAdela.RegressionTests;

public class TimeProviderCookieSesionRegressionTests(PortalFactory fabrica) : IClassFixture<PortalFactory>
{
    [Fact]
    public void Cookie_autenticacion_y_security_stamp_usan_TimeProvider_de_DI()
    {
        var reloj = new RelojControlable();
        using var app = fabrica.WithWebHostBuilder(b =>
            b.ConfigureTestServices(s => s.AddSingleton<TimeProvider>(reloj)));

        var cookieOpts = app.Services
            .GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(IdentityConstants.ApplicationScheme);
        var stampOpts = app.Services
            .GetRequiredService<IOptions<SecurityStampValidatorOptions>>()
            .Value;

        Assert.Same(reloj, cookieOpts.TimeProvider);
        Assert.Same(reloj, stampOpts.TimeProvider);
    }
}
