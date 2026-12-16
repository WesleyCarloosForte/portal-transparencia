using Microsoft.Extensions.Logging;

namespace TransparenciaPuertoAdela.Security.Identidad;

/// <summary>
/// Paramore.Brighter almacena un <see cref="ILoggerFactory"/> estatico global en ApplicationLogging.LoggerFactory.
/// Esta fabrica estable vive todo el proceso y delega en la fabrica activa no desechada, evitando
/// ObjectDisposedException cuando instancias secundarias del host hacen Dispose().
/// </summary>
internal sealed class LoggerFactoryBrighterEstable : ILoggerFactory
{
    public static LoggerFactoryBrighterEstable Instancia { get; } = new();

    private readonly Lock _sync = new();
    private readonly List<ILoggerFactory> _fabricas = [];

    private LoggerFactoryBrighterEstable()
    {
    }

    public void Registrar(ILoggerFactory? fabrica)
    {
        if (fabrica is null || ReferenceEquals(fabrica, this))
        {
            return;
        }

        lock (_sync)
        {
            if (!_fabricas.Any(f => ReferenceEquals(f, fabrica)))
            {
                _fabricas.Add(fabrica);
            }
        }
    }

    public void Quitar(ILoggerFactory? fabrica)
    {
        if (fabrica is null)
        {
            return;
        }

        lock (_sync)
        {
            for (var i = _fabricas.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(_fabricas[i], fabrica))
                {
                    _fabricas.RemoveAt(i);
                }
            }
        }
    }

    internal ILoggerFactory? ActivaActual()
    {
        lock (_sync)
        {
            return _fabricas.Count > 0 ? _fabricas[^1] : null;
        }
    }

    public ILogger CreateLogger(string categoryName) => new LoggerEstableBrighter(this, categoryName);

    public void AddProvider(ILoggerProvider provider)
    {
    }

    public void Dispose()
    {
    }
}
