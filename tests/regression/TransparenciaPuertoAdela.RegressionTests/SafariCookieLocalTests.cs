using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using TransparenciaPuertoAdela.Security.Identidad;

namespace TransparenciaPuertoAdela.RegressionTests;

public class SafariCookieLocalTests
{
    private sealed class FakeHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "Tests";
        public string ContentRootPath { get; set; } = Directory.GetCurrentDirectory();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static CookieSecurePolicy ObtenerPolitica(string entorno)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IHostEnvironment>(new FakeHostEnvironment(entorno));
        var config = new ConfigurationBuilder().Build();
        services.AgregarSeguridadPortal(config);
        using var sp = services.BuildServiceProvider();
        var monitor = sp.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>();
        return monitor.Get(IdentityConstants.ApplicationScheme).Cookie.SecurePolicy;
    }

    [Fact]
    public void Cookie_sesion_es_SameAsRequest_en_Development_para_Safari_local()
    {
        Assert.Equal(CookieSecurePolicy.SameAsRequest, ObtenerPolitica(Environments.Development));
    }

    [Fact]
    public void Cookie_sesion_es_Always_en_Production()
    {
        Assert.Equal(CookieSecurePolicy.Always, ObtenerPolitica(Environments.Production));
    }
}
