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
    private readonly int _limitePublico;
    private readonly bool _eliminarArchivos;

    public PortalFactory() : this(null, 100_000, 100_000, null)
    {
    }

    private PortalFactory(string? nombreBdExistente, int limiteLogin, int limitePublico, string? rutaArchivos)
    {
        _limiteLogin = limiteLogin;
        _limitePublico = limitePublico;
        _eliminarArchivos = rutaArchivos is null;
        RutaArchivos = rutaArchivos ?? Path.Combine(Path.GetTempPath(), "portal-test-" + Guid.NewGuid().ToString("N"));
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

    public static PortalFactory Con(string? nombreBdExistente = null, int limiteLogin = 100_000,
        int limitePublico = 100_000, string? rutaArchivos = null) =>
        new(nombreBdExistente, limiteLogin, limitePublico, rutaArchivos);

    /// <summary>Carpeta privada de archivos de esta instancia (se borra al terminar salvo que se haya compartido).</summary>
    public string RutaArchivos { get; }

    public string NombreBd { get; }

    public string CadenaConexion { get; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Portal", CadenaConexion);
        builder.UseSetting("ADMIN_EMAIL", AdminEmail);
        builder.UseSetting("ADMIN_PASSWORD", AdminPassword);
        builder.UseSetting("RateLimit:Login:PermitLimit", _limiteLogin.ToString());
        builder.UseSetting("RateLimit:Publico:PermitLimit", _limitePublico.ToString());
        builder.UseSetting("Almacenamiento:RutaRaiz", RutaArchivos);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && _eliminarBd)
        {
            BaseDatosPrueba.Eliminar(NombreBd);
        }

        if (disposing && _eliminarArchivos && Directory.Exists(RutaArchivos))
        {
            Directory.Delete(RutaArchivos, recursive: true);
        }
    }
}
