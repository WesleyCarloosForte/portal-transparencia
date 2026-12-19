using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace TransparenciaPuertoAdela.Importer;

/// <summary>
/// Inventario de un zip local (SOLO LECTURA): recalcula SHA-256 en streaming sin extraer nada a disco,
/// lo compara con el declarado en inventario.csv del propio zip y detecta duplicados por contenido.
/// </summary>
public static class ZipInventoryRunner
{
    public const string InventoryEntry = "inventario.csv";

    public static async Task<ZipInventoryResult> RunAsync(string zipPath, IReadOnlyDictionary<string, IReadOnlyList<PageMatch>>? evidence = null, CancellationToken ct = default)
    {
        using var fs = new FileStream(zipPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var zip = new ZipArchive(fs, ZipArchiveMode.Read);
        var entries = new Dictionary<string, ZipArchiveEntry>(StringComparer.Ordinal);
        foreach (var e in zip.Entries) if (!e.FullName.EndsWith('/')) entries.TryAdd(e.FullName, e);

        if (!entries.TryGetValue(InventoryEntry, out var inv)) throw new InvalidDataException($"El zip no contiene {InventoryEntry}");
        string csv;
        using (var s = inv.Open())
        using (var r = new StreamReader(s, new UTF8Encoding(false), true)) csv = await r.ReadToEndAsync(ct);
        var declared = CsvReader.ParseWithHeader(csv);

        var rows = new List<ZipInventoryRow>();
        var used = new HashSet<string>(StringComparer.Ordinal);
        var declaredEmpty = new List<string>();
        var omitted = 0;
        foreach (var d in declared)
        {
            ct.ThrowIfCancellationRequested();
            var ruta = Get(d, "ruta") ?? "";
            var url = Get(d, "url") ?? "";
            if (WpAssetFilter.ShouldOmit(ruta, url))
            {
                omitted++;
                if (!string.IsNullOrEmpty(ruta)) used.Add(ruta);
                continue;
            }
            var decl = Get(d, "sha256")?.ToLowerInvariant();
            long? declBytes = long.TryParse(Get(d, "bytes"), out var db) ? db : null;
            string? calc = null; long? calcBytes = null; string? estado = null;
            if (decl is null) declaredEmpty.Add(ruta);
            if (entries.TryGetValue(ruta, out var entry) && IsSafeName(ruta))
            {
                used.Add(ruta);
                using var es = entry.Open();
                using var counting = new CountingStream(es);
                calc = Convert.ToHexStringLower(await SHA256.HashDataAsync(counting, ct));
                calcBytes = counting.Count;
            }
            else estado = "faltante_en_zip";
            var titulo = Get(d, "title"); var anio = Get(d, "anio_publicacion");
            var needs = RowNeedsReview(d);
            string? provisorio = null, motivo = null, recTitulo = null, fuente = null, fechaPag = null, periodo = null;
            if (needs)
            {
                provisorio = OriginalName(Get(d, "url"));
                motivo = "sin titulo/fecha en portal original";
                if (evidence is not null && Get(d, "url") is { } u && evidence.TryGetValue(u, out var ms))
                {
                    var res = MetadataResolver.Resolve(ms, provisorio);
                    recTitulo = res.Titulo; fechaPag = res.FechaPublicacionPagina; periodo = res.PeriodoDocumento;
                    if (res.Titulo is not null)
                    {
                        fuente = res.Fuente;
                        // Solo el texto del enlace o la página del adjunto identifican al archivo; el encabezado de la entrada es heredado.
                        if (res.Fuente is "link_text" or "attachment_page") { needs = false; motivo = null; }
                        else motivo = "titulo heredado de la entrada que contiene la imagen";
                    }
                    else fuente = "nombre_archivo";
                }
            }
            var errorOrigen = Get(d, "error");
            if (errorOrigen is not null) estado = (estado is null ? "" : estado + ";") + "error_origen";
            rows.Add(new ZipInventoryRow(
                ruta, Get(d, "url") ?? "", declBytes, calcBytes, calc, decl,
                calc is not null && decl is not null && calc == decl, null,
                SectionsOf(Get(d, "secciones")), anio, titulo, estado,
                provisorio, needs, motivo, UploadMonth(Get(d, "url")), recTitulo, fuente, fechaPag, periodo));
        }

        // Grupos de duplicado por contenido: se agrupan por sha256 calculado (solo con 2+ filas distintas).
        var groups = rows.Where(r => r.Sha256Calculado is not null)
            .GroupBy(r => r.Sha256Calculado!).Where(g => g.Count() > 1).ToDictionary(g => g.Key, g => g.Key[..16]);
        for (var i = 0; i < rows.Count; i++)
            if (rows[i].Sha256Calculado is { } h && groups.TryGetValue(h, out var gid)) rows[i] = rows[i] with { GrupoDuplicado = gid };

        var outside = entries.Keys
            .Where(k => !used.Contains(k) && k.StartsWith("archivos/", StringComparison.Ordinal) && !WpAssetFilter.ShouldOmit(k, null))
            .OrderBy(k => k, StringComparer.Ordinal)
            .ToList();
        var hashed = rows.Count(r => r.Sha256Calculado is not null);
        var summary = new ZipInventorySummary(
            rows.Count, entries.Count, hashed,
            rows.Count(r => r.Coincide),
            rows.Count(r => r.Sha256Calculado is not null && r.Sha256Declarado is not null && !r.Coincide),
            declaredEmpty.Count,
            rows.Count(r => r.Sha256Calculado is null),
            outside.Count,
            rows.Count(r => r.BytesCalculados is not null && r.BytesDeclarados is not null && r.BytesCalculados != r.BytesDeclarados),
            rows.Where(r => r.Sha256Calculado is not null).Select(r => r.Sha256Calculado).Distinct().Count(),
            groups.Count, rows.Count(r => r.GrupoDuplicado is not null),
            rows.Count(r => string.IsNullOrWhiteSpace(r.Titulo)),
            rows.Count(r => string.IsNullOrWhiteSpace(r.AnioPublicacion)),
            rows.Sum(r => r.BytesCalculados ?? 0),
            rows.Count(r => r.NeedsReview), rows.Count(r => r.TituloRecuperado is not null),
            rows.Count(r => r.FechaPublicacionPagina is not null), rows.Count(r => r.PeriodoDocumento is not null),
            omitted);
        return new ZipInventoryResult(rows, summary, outside, declaredEmpty);
    }

    /// <summary>Rutas del inventario deben ser relativas y bajo archivos/ (nunca se extrae, pero se valida igualmente).</summary>
    public static bool IsSafeName(string n) =>
        n.StartsWith("archivos/", StringComparison.Ordinal) && !n.StartsWith('/') && !n.Contains('\\') && !n.Split('/').Any(seg => seg == ".." || seg == ".");

    /// <summary>Fila sin título o sin año de publicación en el portal original.</summary>
    public static bool RowNeedsReview(Dictionary<string, string> d) => Get(d, "title") is null || Get(d, "anio_publicacion") is null;

    public static async Task<List<Dictionary<string, string>>> ReadDeclaredAsync(string zipPath, CancellationToken ct = default)
    {
        using var fs = new FileStream(zipPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var zip = new ZipArchive(fs, ZipArchiveMode.Read);
        var inv = zip.GetEntry(InventoryEntry) ?? throw new InvalidDataException($"El zip no contiene {InventoryEntry}");
        using var s = inv.Open();
        using var r = new StreamReader(s, new UTF8Encoding(false), true);
        return CsvReader.ParseWithHeader(await r.ReadToEndAsync(ct));
    }

    /// <summary>Nombre original del archivo (último segmento de la URL, decodificado, sin extensión).</summary>
    public static string? OriginalName(string? url)
    {
        if (url is null || !Uri.TryCreate(url, UriKind.Absolute, out var u)) return null;
        var seg = Uri.UnescapeDataString(u.AbsolutePath.Split('/').LastOrDefault() ?? "");
        var name = Path.GetFileNameWithoutExtension(seg);
        return string.IsNullOrWhiteSpace(name) ? null : name;
    }

    /// <summary>AAAA-MM de wp-content/uploads/AAAA/MM/ (mes de SUBIDA a WordPress, no período del documento).</summary>
    public static string? UploadMonth(string? url)
    {
        var m = System.Text.RegularExpressions.Regex.Match(url ?? "", @"/wp-content/uploads/((?:19|20)\d{2})/(0[1-9]|1[0-2])/");
        return m.Success ? $"{m.Groups[1].Value}-{m.Groups[2].Value}" : null;
    }

    private static string? Get(Dictionary<string, string> d, string k) =>
        d.TryGetValue(k, out var v) && !string.IsNullOrWhiteSpace(v) ? v.Trim() : null;

    internal static string? SectionsOf(string? json)
    {
        if (json is null) return null;
        try
        {
            var arr = JsonSerializer.Deserialize<string[]>(json);
            return arr is { Length: > 0 } ? string.Join('|', arr) : null;
        }
        catch (JsonException) { return json; }
    }
}
