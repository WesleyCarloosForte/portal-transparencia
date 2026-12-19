namespace TransparenciaPuertoAdela.Domain.Contenidos;

/// <summary>Grupos validos de los contenidos institucionales.</summary>
public static class GruposContenido
{
    public const string Servicio = "servicio";
    public const string Autoridad = "autoridad";
    public const string Ciudad = "ciudad";
    public const string Contacto = "contacto";

    public static readonly IReadOnlyList<string> Todos = [Servicio, Autoridad, Ciudad, Contacto];

    public static bool EsValido(string? grupo) => grupo is not null && Todos.Contains(grupo);
}
