using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace TransparenciaPuertoAdela.IntegrationTests;

/// <summary>API real contra un PostgreSQL real con una BD efimera por fabrica.</summary>
public sealed class PortalFactory : WebApplicationFactory<Program>
{
    public const string AdminEmail = "superadmin@test.local";
    public const string AdminPassword = "Superadmin-Prueba-2026";
    public const string PasswordUsuarios = "Contrasena-Prueba-12345";

    private readonly bool _eliminarBd;
    private readonly int _limiteLogin;

    public PortalFactory() : this(null, 100_000)
    {
    }

    private PortalFactory(string? nombreBdExistente, int limiteLogin)
    {
        _limiteLogin = limiteLogin;
        if (nombreBdExistente is null)
        {
            CadenaConexion = BaseDatosPrueba.Crear(out var nombre);
            NombreBd = nombre;
            _eliminarBd = true;
        }
        else
        {
            NombreBd = nombreBdExistente;
            CadenaConexion = BaseDatosPrueba.ConCadena(nombreBdExistente);
        }
    }

    public static PortalFactory Con(string? nombreBdExistente = null, int limiteLogin = 100_000) =>
        new(nombreBdExistente, limiteLogin);

    public string NombreBd { get; }

    public string CadenaConexion { get; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Portal", CadenaConexion);
        builder.UseSetting("ADMIN_EMAIL", AdminEmail);
        builder.UseSetting("ADMIN_PASSWORD", AdminPassword);
        builder.UseSetting("RateLimit:Login:PermitLimit", _limiteLogin.ToString());
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && _eliminarBd)
        {
            BaseDatosPrueba.Eliminar(NombreBd);
        }
    }
}
