using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Paramore.Brighter;
using TransparenciaPuertoAdela.Contracts.Seguridad;
using TransparenciaPuertoAdela.IntegrationTests;

namespace TransparenciaPuertoAdela.RegressionTests;

/// <summary>
/// Regresion: Paramore.Brighter guarda una referencia estatica global en ApplicationLogging.LoggerFactory.
/// Cuando una instancia secundaria (PortalFactory.Con) construye CommandProcessor y luego hace Dispose(),
/// ApplicationLogging.LoggerFactory quedaba apuntando a un LoggerFactory desechado y los siguientes comandos
/// en instancias vivas lanzaban ObjectDisposedException (HTTP 500).
/// </summary>
public class BrighterInstanciasMultiplesRegressionTests
{
    [Fact]
    public async Task Desechar_instancia_secundaria_no_corrompe_command_processor_de_instancia_viva()
    {
        using var principal = new PortalFactory();
        var (email, _) = await SembradoPrueba.CrearUsuarioAsync(principal, Roles.EditorPublicador);
        using var cliente = await SembradoPrueba.IniciarSesionAsync(principal, email);

        var moduloResp = await cliente.PostAsync("/api/admin/modulos", new { nombre = "Modulo Principal", orden = 1 });
        Assert.Equal(HttpStatusCode.Created, moduloResp.StatusCode);
        var modulo = await moduloResp.LeerAsync();
        var moduloId = modulo.GetProperty("id").GetGuid();
        var slug = modulo.GetProperty("slug").GetString();

        // Instancia secundaria sobre la misma BD: construye IAmACommandProcessor y se desecha.
        using (var secundaria = PortalFactory.Con(principal.NombreBd))
        {
            using var scope = secundaria.Services.CreateScope();
            _ = scope.ServiceProvider.GetRequiredService<IAmACommandProcessor>();
            using var cliSecundario = await SembradoPrueba.IniciarSesionAsync(secundaria, email);
            Assert.Equal(HttpStatusCode.OK, (await cliSecundario.GetAsync("/api/admin/modulos")).StatusCode);
        }

        // En la instancia principal aun viva, el pipeline de ActualizarModuloCommand no debe fallar con 500.
        var putViejo = await cliente.PutAsync($"/api/admin/modulos/{moduloId}", new
        {
            parentId = (Guid?)null,
            slug,
            nombre = "Modulo Editado",
            orden = 1,
            visible = true,
            versionEsperada = 999,
        });
        Assert.Equal(HttpStatusCode.Conflict, putViejo.StatusCode);
    }
}
