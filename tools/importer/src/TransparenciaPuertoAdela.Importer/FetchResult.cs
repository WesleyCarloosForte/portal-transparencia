namespace TransparenciaPuertoAdela.Importer;

public sealed record FetchResult(
    int StatusCode,
    Uri FinalUrl,
    string? ContentType,
    long? ContentLength,
    string? Filename,
    byte[]? Body);
