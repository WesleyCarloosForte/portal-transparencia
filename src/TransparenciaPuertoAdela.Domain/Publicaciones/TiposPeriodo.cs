namespace TransparenciaPuertoAdela.Domain.Publicaciones;

public static class TiposPeriodo
{
    public const string Mensual = "mensual";
    public const string Trimestral = "trimestral";
    public const string Cuatrimestral = "cuatrimestral";
    public const string Semestral = "semestral";
    public const string Anual = "anual";
    public const string Eventual = "eventual";

    public static readonly IReadOnlyList<string> Todos =
        [Mensual, Trimestral, Cuatrimestral, Semestral, Anual, Eventual];
}
