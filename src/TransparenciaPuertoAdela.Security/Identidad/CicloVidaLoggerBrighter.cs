using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Paramore.Brighter.Logging;

namespace TransparenciaPuertoAdela.Security.Identidad;

internal sealed class CicloVidaLoggerBrighter : IDisposable
{
    private readonly ILoggerFactory? _fabrica;

    public CicloVidaLoggerBrighter(IServiceProvider sp)
    {
        _fabrica = sp.GetService<ILoggerFactory>();
        LoggerFactoryBrighterEstable.Instancia.Registrar(_fabrica);
        ApplicationLogging.LoggerFactory = LoggerFactoryBrighterEstable.Instancia;
    }

    public void Dispose() => LoggerFactoryBrighterEstable.Instancia.Quitar(_fabrica);
}
