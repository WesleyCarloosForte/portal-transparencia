namespace TransparenciaPuertoAdela.Importer.Tests;

public sealed class RecordingDelayProvider : IDelayProvider
{
    public List<TimeSpan> Delays { get; } = [];
    public Task DelayAsync(TimeSpan delay, CancellationToken ct) { Delays.Add(delay); return Task.CompletedTask; }
}
