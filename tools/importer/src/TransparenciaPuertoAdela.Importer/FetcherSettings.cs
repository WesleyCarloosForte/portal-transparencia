namespace TransparenciaPuertoAdela.Importer;

public sealed record FetcherSettings(
    TimeSpan Delay,
    TimeSpan Timeout,
    long MaxBytes,
    string UserAgent,
    int MaxRedirects = 5);
