using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Persistence.Auditoria;

namespace TransparenciaPuertoAdela.Persistence;

public static class PersistenciaServiceCollectionExtensions
{
    public static IServiceCollection AgregarPersistencia(this IServiceCollection services, string cadenaConexion)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddDbContext<PortalDbContext>(o => o.UseNpgsql(cadenaConexion));
        services.AddScoped<IAuditoriaRepositorio, AuditoriaRepositorio>();
        return services;
    }
}
