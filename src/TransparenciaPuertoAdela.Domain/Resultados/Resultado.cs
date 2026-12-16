namespace TransparenciaPuertoAdela.Domain.Resultados;

/// <summary>Resultado de un caso de uso (sin excepciones para flujos esperados).</summary>
public sealed record Resultado<T>(
    EstadoResultado Estado,
    T? Valor = default,
    string? Detalle = null,
    IReadOnlyDictionary<string, string[]>? Errores = null,
    string? Codigo = null)
{
    public bool EsOk => Estado == EstadoResultado.Ok;

    public static Resultado<T> Ok(T valor) => new(EstadoResultado.Ok, valor);

    public static Resultado<T> Falla(EstadoResultado estado, string? detalle = null,
        IReadOnlyDictionary<string, string[]>? errores = null, string? codigo = null) =>
        new(estado, default, detalle, errores, codigo);
}
