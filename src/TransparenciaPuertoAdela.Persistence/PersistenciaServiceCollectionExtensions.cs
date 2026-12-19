using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TransparenciaPuertoAdela.Domain.Archivos;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Domain.Contenidos;
using TransparenciaPuertoAdela.Domain.Modulos;
using TransparenciaPuertoAdela.Domain.Publicaciones;
using TransparenciaPuertoAdela.Persistence.Archivos;
using TransparenciaPuertoAdela.Persistence.Auditoria;
using TransparenciaPuertoAdela.Persistence.Contenidos;
using TransparenciaPuertoAdela.Persistence.Modulos;
using TransparenciaPuertoAdela.Persistence.Publicaciones;

namespace TransparenciaPuertoAdela.Persistence;

public static class PersistenciaServiceCollectionExtensions
{
    public static IServiceCollection AgregarPersistencia(this IServiceCollection services, string cadenaConexion)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddDbContext<PortalDbContext>(o => o.UseNpgsql(cadenaConexion));
        services.AddScoped<IAuditoriaRepositorio, AuditoriaRepositorio>();
        services.AddScoped<IModuloRepositorio, ModuloRepositorio>();
        services.AddScoped<IContenidoRepositorio, ContenidoRepositorio>();
        services.AddScoped<IArchivoRepositorio, ArchivoRepositorio>();
        services.AddScoped<IPublicacionRepositorio, PublicacionRepositorio>();
        return services;
    }
}
