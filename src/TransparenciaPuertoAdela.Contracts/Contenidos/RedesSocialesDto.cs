namespace TransparenciaPuertoAdela.Contracts.Contenidos;

public sealed record RedesSocialesDto(
    string? FacebookUrl,
    string? InstagramUrl,
    IReadOnlyList<string> InstagramPostsUrls,
    bool VisibleEnInicio,
    int Version);
