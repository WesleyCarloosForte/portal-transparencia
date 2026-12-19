namespace TransparenciaPuertoAdela.Domain.Contenidos;

/// <summary>Grupos validos de los contenidos institucionales.</summary>
public static class GruposContenido
{
    public const string Servicio = "servicio";
    public const string Autoridad = "autoridad";
    public const string Ciudad = "ciudad";
    public const string Contacto = "contacto";
    public const string Redes = "redes";

    public static readonly IReadOnlyList<string> Todos = [Servicio, Autoridad, Ciudad, Contacto, Redes];

    public static bool EsValido(string? grupo) => grupo is not null && Todos.Contains(grupo);
}
