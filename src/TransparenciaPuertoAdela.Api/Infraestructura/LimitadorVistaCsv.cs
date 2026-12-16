namespace TransparenciaPuertoAdela.Api.Infraestructura;

/// <summary>Limite global de lecturas CSV simultaneas: no encola, rechaza de inmediato.</summary>
public sealed class LimitadorVistaCsv(Microsoft.Extensions.Options.IOptions<OpcionesVistaCsv> opciones) : IDisposable
{
    private readonly SemaphoreSlim _cupos = new(Math.Max(1, opciones.Value.ConcurrenciaMaxima));

    /// <summary>Devuelve un cupo (liberar con Dispose) o null si no hay ninguno libre.</summary>
    public IDisposable? Intentar() => _cupos.Wait(0) ? new Cupo(_cupos) : null;

    public void Dispose() => _cupos.Dispose();

    private sealed class Cupo(SemaphoreSlim s) : IDisposable
    {
        private int _liberado;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _liberado, 1) == 0)
            {
                s.Release();
            }
        }
    }
}
