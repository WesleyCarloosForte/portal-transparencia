namespace TransparenciaPuertoAdela.Importer;

public interface IDelayProvider
{
    Task DelayAsync(TimeSpan delay, CancellationToken ct);
}
