using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace TransparenciaPuertoAdela.IntegrationTests;

public class ExpiracionSesionTests(PortalFactory fabrica) : IClassFixture<PortalFactory>
{
    [Fact]
    public async Task Sesion_expira_tras_30_minutos_sin_actividad()
    {
        var reloj = new RelojControlable();
        using var app = fabrica.WithWebHostBuilder(b =>
            b.ConfigureTestServices(s => s.AddSingleton<TimeProvider>(reloj)));

        using var c = new ClienteApi(app);
        var login = await c.LoginAsync(PortalFactory.AdminEmail, PortalFactory.AdminPassword);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var me1 = await c.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, me1.StatusCode);

        reloj.Avanzar(TimeSpan.FromMinutes(31));

        var me2 = await c.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, me2.StatusCode);
    }

    [Fact]
    public async Task Sesion_se_renueva_con_sliding_expiration_y_expira_tras_inactividad()
    {
        var reloj = new RelojControlable();
        using var app = fabrica.WithWebHostBuilder(b =>
            b.ConfigureTestServices(s => s.AddSingleton<TimeProvider>(reloj)));

        using var c = new ClienteApi(app);
        var login = await c.LoginAsync(PortalFactory.AdminEmail, PortalFactory.AdminPassword);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        reloj.Avanzar(TimeSpan.FromMinutes(20));

        // La peticion a los 20 min renueva la cookie portal.sid por SlidingExpiration
        var me1 = await c.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, me1.StatusCode);

        // Otros 20 min (40 min totales desde el login inicial) sigue activa
        reloj.Avanzar(TimeSpan.FromMinutes(20));
        var me2 = await c.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, me2.StatusCode);

        // 31 min sin actividad -> expira
        reloj.Avanzar(TimeSpan.FromMinutes(31));
        var me3 = await c.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, me3.StatusCode);
    }
}
