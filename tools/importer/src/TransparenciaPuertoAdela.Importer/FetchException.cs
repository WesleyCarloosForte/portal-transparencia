namespace TransparenciaPuertoAdela.Importer;

/// <summary>Error de una petición individual; el código va al campo <c>error</c> del manifiesto.</summary>
public sealed class FetchException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
