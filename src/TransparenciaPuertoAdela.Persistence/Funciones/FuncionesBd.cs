namespace TransparenciaPuertoAdela.Persistence.Funciones;

/// <summary>Funciones de BD usables en LINQ (se traducen a SQL; no se ejecutan en memoria).</summary>
public static class FuncionesBd
{
    /// <summary>minusculas y sin acentos (<c>normalizar_busqueda</c>); la misma funcion que usa el trigger de revisiones.</summary>
    public static string Normalizar(string texto) =>
        throw new NotSupportedException("Solo se puede usar dentro de consultas EF Core.");

    /// <summary>Escapa % _ \ para usar el texto dentro de un LIKE.</summary>
    public static string EscaparLike(string texto) =>
        texto.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);
}
