namespace TransparenciaPuertoAdela.Domain.Publicaciones;

/// <summary>Representacion textual estable (BD y JSON) de <see cref="EstadoPublicacion"/>.</summary>
public static class TextosEstado
{
    public static string Texto(this EstadoPublicacion estado) => estado switch
    {
        EstadoPublicacion.Draft => "draft",
        EstadoPublicacion.InReview => "in_review",
        EstadoPublicacion.Approved => "approved",
        EstadoPublicacion.Rejected => "rejected",
        EstadoPublicacion.Published => "published",
        EstadoPublicacion.Archived => "archived",
        _ => throw new ArgumentOutOfRangeException(nameof(estado)),
    };

    public static EstadoPublicacion Parsear(string texto) =>
        TryParsear(texto, out var e) ? e : throw new ArgumentException($"Estado desconocido: {texto}", nameof(texto));

    public static bool TryParsear(string? texto, out EstadoPublicacion estado)
    {
        foreach (var e in Enum.GetValues<EstadoPublicacion>())
        {
            if (string.Equals(e.Texto(), texto, StringComparison.Ordinal))
            {
                estado = e;
                return true;
            }
        }

        estado = default;
        return false;
    }

    public static readonly IReadOnlyList<string> Todos =
        Enum.GetValues<EstadoPublicacion>().Select(e => e.Texto()).ToList();
}
