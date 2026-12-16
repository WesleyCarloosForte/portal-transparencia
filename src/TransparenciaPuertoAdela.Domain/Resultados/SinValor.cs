namespace TransparenciaPuertoAdela.Domain.Resultados;

/// <summary>Valor vacio para casos de uso sin retorno (204).</summary>
public sealed record SinValor
{
    public static readonly SinValor Instancia = new();
}
