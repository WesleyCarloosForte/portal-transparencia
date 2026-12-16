using Microsoft.Extensions.Logging;

namespace TransparenciaPuertoAdela.Security.Identidad;

internal sealed class ProveedorServiciosBrighter(IServiceProvider interno, ILoggerFactory loggerFactory) : IServiceProvider
{
    public object? GetService(Type serviceType) =>
        serviceType == typeof(ILoggerFactory) ? loggerFactory : interno.GetService(serviceType);
}
