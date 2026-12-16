namespace TransparenciaPuertoAdela.Importer;

public sealed record CliOptions(
    string Seed,
    IReadOnlyList<string> AllowHosts,
    bool AllowWww,
    string OutDir,
    int DelayMs,
    int TimeoutS,
    long MaxBytes,
    string UserAgent,
    bool DryRun);
