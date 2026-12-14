using System.Text.RegularExpressions;

namespace TransparenciaPuertoAdela.Importer;

public sealed record ResolvedMetadata(string? Titulo, string? Fuente, string? FechaPublicacionPagina, string? PeriodoDocumento);

/// <summary>Elige título/fecha/periodo a partir de la evidencia de páginas. Nunca infiere: sin evidencia, NULL.</summary>
public static partial class MetadataResolver
{
    private static readonly HashSet<string> Generic = new(StringComparer.OrdinalIgnoreCase)
    { "descargar", "descarga", "ver", "aquí", "aqui", "click aquí", "clic aquí", "leer más", "leer mas", "más información", "download", "imagen", "cargando" };

    [GeneratedRegex(@"\b(enero|febrero|marzo|abril|mayo|junio|julio|agosto|septiembre|setiembre|octubre|noviembre|diciembre)\s+(?:de\s+)?(?:19|20)\d{2}\b", RegexOptions.IgnoreCase)]
    private static partial Regex Period();
    [GeneratedRegex(@"^[\w\-. ()]+\.(jpe?g|png|svg|gif|webp|pdf|xlsx?|csv)$", RegexOptions.IgnoreCase)]
    private static partial Regex FileLike();

    public static ResolvedMetadata Resolve(IReadOnlyList<PageMatch> matches, string? fileNameNoExt)
    {
        var ordered = matches.OrderBy(m => m.Match == "exacto" ? 0 : 1).ToList();
        string? title = null, source = null;
        foreach (var m in ordered)
        {
            if (Usable(m.LinkText, fileNameNoExt)) { title = m.LinkText; source = "link_text"; break; }
            if (Usable(m.Alt, fileNameNoExt)) { title = m.Alt; source = "link_text"; break; }
        }
        if (title is null)
            foreach (var m in ordered)
                if (Usable(m.Heading, fileNameNoExt)) { title = m.Heading; source = "encabezado"; break; }
        var fecha = ordered.FirstOrDefault(m => m.Fecha is not null)?.Fecha;
        string? periodo = null;
        if (title is not null && Period().Match(title) is { Success: true } pm) periodo = pm.Value;
        return new ResolvedMetadata(title, source, fecha, periodo);
    }

    private static bool Usable(string? t, string? fileName) =>
        !string.IsNullOrWhiteSpace(t) && t.Trim().Length >= 3 && !Generic.Contains(t.Trim()) && !FileLike().IsMatch(t.Trim())
        && !string.Equals(Norm(t), Norm(fileName), StringComparison.OrdinalIgnoreCase);

    private static string Norm(string? s) => Regex.Replace(s ?? "", @"[\s_\-.]+", "");
}
