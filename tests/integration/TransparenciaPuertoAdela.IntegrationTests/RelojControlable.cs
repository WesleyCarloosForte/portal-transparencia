namespace TransparenciaPuertoAdela.IntegrationTests;

/// <summary>Reloj controlable para pruebas de expiracion de sesion y renovacion deslizante.</summary>
public sealed class RelojControlable : TimeProvider
{
    private readonly Lock _lock = new();
    private DateTimeOffset _ahora;

    public RelojControlable(DateTimeOffset? inicio = null)
    {
        _ahora = inicio ?? new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero);
    }

    public override DateTimeOffset GetUtcNow()
    {
        lock (_lock)
        {
            return _ahora;
        }
    }

    public void Avanzar(TimeSpan delta)
    {
        lock (_lock)
        {
            _ahora = _ahora.Add(delta);
        }
    }
}
