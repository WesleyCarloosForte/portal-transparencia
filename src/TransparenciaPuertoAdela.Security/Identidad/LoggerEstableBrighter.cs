using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace TransparenciaPuertoAdela.Security.Identidad;

internal sealed class LoggerEstableBrighter(LoggerFactoryBrighterEstable origen, string categoria) : ILogger
{
    private readonly Lock _sync = new();
    private ILoggerFactory? _ultimaFabrica;
    private ILogger _logger = NullLogger.Instance;

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull
    {
        try
        {
            return Resolver().BeginScope(state);
        }
        catch (ObjectDisposedException)
        {
            Invalidar();
            return null;
        }
    }

    public bool IsEnabled(LogLevel logLevel)
    {
        try
        {
            return Resolver().IsEnabled(logLevel);
        }
        catch (ObjectDisposedException)
        {
            Invalidar();
            return false;
        }
    }

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        try
        {
            Resolver().Log(logLevel, eventId, state, exception, formatter);
        }
        catch (ObjectDisposedException)
        {
            Invalidar();
        }
    }

    private ILogger Resolver()
    {
        var actual = origen.ActivaActual();
        if (actual is null)
        {
            return NullLogger.Instance;
        }

        lock (_sync)
        {
            actual = origen.ActivaActual();
            if (actual is null)
            {
                _ultimaFabrica = null;
                _logger = NullLogger.Instance;
                return NullLogger.Instance;
            }

            if (!ReferenceEquals(actual, _ultimaFabrica))
            {
                try
                {
                    _logger = actual.CreateLogger(categoria);
                    _ultimaFabrica = actual;
                }
                catch (ObjectDisposedException)
                {
                    _ultimaFabrica = null;
                    _logger = NullLogger.Instance;
                }
            }

            return _logger;
        }
    }

    private void Invalidar()
    {
        lock (_sync)
        {
            _ultimaFabrica = null;
            _logger = NullLogger.Instance;
        }
    }
}
