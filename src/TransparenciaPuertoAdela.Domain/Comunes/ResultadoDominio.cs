namespace TransparenciaPuertoAdela.Domain.Comunes;

/// <summary>Resultado puro de una regla de dominio: valor o error tipado (sin excepciones).</summary>
public sealed record ResultadoDominio<T>(T? Valor, ErrorDominio? Error)
{
    public bool EsOk => Error is null;

    public static ResultadoDominio<T> Ok(T valor) => new(valor, null);

    public static ResultadoDominio<T> Falla(CodigoError codigo, string mensaje,
        IReadOnlyDictionary<string, string[]>? campos = null) =>
        new(default, new ErrorDominio(codigo, mensaje, campos));

    public static ResultadoDominio<T> Falla(ErrorDominio error) => new(default, error);
}
