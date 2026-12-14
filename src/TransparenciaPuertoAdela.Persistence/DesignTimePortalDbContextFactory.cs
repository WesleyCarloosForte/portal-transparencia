using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TransparenciaPuertoAdela.Persistence;

/// <summary>Solo para `dotnet ef migrations add`; no se usa en runtime ni lleva credenciales reales.</summary>
public sealed class DesignTimePortalDbContextFactory : IDesignTimeDbContextFactory<PortalDbContext>
{
    public PortalDbContext CreateDbContext(string[] args)
    {
        var cadena = Environment.GetEnvironmentVariable("PORTAL_DESIGNTIME_CONNECTION")
                     ?? "Host=localhost;Database=diseno;Username=diseno";
        var opciones = new DbContextOptionsBuilder<PortalDbContext>().UseNpgsql(cadena).Options;
        return new PortalDbContext(opciones);
    }
}
