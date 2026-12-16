namespace TransparenciaPuertoAdela.Domain.Publicaciones;

public static class EventosRevision
{
    public const string Creada = "creada";
    public const string Editada = "editada";
    public const string NuevaVersion = "nueva_version";
    public const string Enviada = "enviada";
    public const string Aprobada = "aprobada";
    public const string Rechazada = "rechazada";
    public const string Publicada = "publicada";
    public const string Reemplazada = "reemplazada";
    public const string Archivada = "archivada";

    public static readonly IReadOnlyList<string> Todos =
        [Creada, Editada, NuevaVersion, Enviada, Aprobada, Rechazada, Publicada, Reemplazada, Archivada];
}
