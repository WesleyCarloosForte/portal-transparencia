namespace TransparenciaPuertoAdela.Contracts.Contenidos;

public sealed record ActualizarRedesSocialesRequest(
    string? FacebookUrl,
    string? InstagramUrl,
    IReadOnlyList<string> InstagramPostsUrls,
    bool VisibleEnInicio,
    int VersionEsperada);
