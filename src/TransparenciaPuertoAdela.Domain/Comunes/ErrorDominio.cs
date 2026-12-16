namespace TransparenciaPuertoAdela.Domain.Comunes;

public sealed record ErrorDominio(
    CodigoError Codigo,
    string Mensaje,
    IReadOnlyDictionary<string, string[]>? Campos = null);
