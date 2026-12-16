namespace TransparenciaPuertoAdela.Importer;

public sealed record InventoryResult(IReadOnlyList<ManifestRecord> Records, IReadOnlyList<RequestLogEntry> RequestLog, int Documents, string? StoppedReason)
{
    public int TotalLinks => Records.Count;
    public int Duplicates => Records.Count(r => r.DuplicateOf is not null);
    public int Errors => Records.Count(r => r.Error is not null);
}
