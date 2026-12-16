using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace TransparenciaPuertoAdela.Importer;

public static class ManifestWriter
{
    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private static readonly string[] Columns =
    [
        "source_page", "link_url", "final_url", "link_text", "context", "http_status", "content_type",
        "content_length", "filename", "discovered_at", "error", "duplicate_of"
    ];

    public static string ToJsonl(IEnumerable<ManifestRecord> records) =>
        string.Concat(records.Select(r => JsonSerializer.Serialize(r, Json) + "\n"));

    public static string ToCsv(IEnumerable<ManifestRecord> records)
    {
        var sb = new StringBuilder(string.Join(',', Columns)).Append("\r\n");
        foreach (var r in records)
        {
            string?[] cells =
            [
                r.SourcePage, r.LinkUrl, r.FinalUrl, r.LinkText, r.Context, r.HttpStatus?.ToString(),
                r.ContentType, r.ContentLength?.ToString(), r.Filename, r.DiscoveredAt, r.Error, r.DuplicateOf
            ];
            sb.Append(string.Join(',', cells.Select(Escape))).Append("\r\n");
        }
        return sb.ToString();
    }

    internal static string Escape(string? v)
    {
        if (string.IsNullOrEmpty(v)) return string.Empty;
        // Neutraliza inyección de fórmulas (CSV injection) en Excel/Calc.
        if (v[0] is '=' or '+' or '-' or '@' or '\t' or '\r' || v.TrimStart(' ') is [('=' or '+' or '-' or '@'), ..]) v = "'" + v;
        // Excel es-PY usa ';' como separador: neutraliza fórmulas tras ';'.
        v = System.Text.RegularExpressions.Regex.Replace(v, @";(\s*)([=+\-@])", ";$1'$2");
        return v.IndexOfAny([',', '"', '\r', '\n', '\t']) >= 0 ? "\"" + v.Replace("\"", "\"\"") + "\"" : v;
    }

    /// <summary>Escribe manifest.jsonl, manifest.csv y requests.jsonl. No sobreescribe archivos existentes.</summary>
    public static void WriteAll(string dir, InventoryResult result)
    {
        Directory.CreateDirectory(dir);
        var files = new[] { "manifest.jsonl", "manifest.csv", "requests.jsonl" }.Select(f => Path.Combine(dir, f)).ToArray();
        var existing = files.FirstOrDefault(File.Exists);
        if (existing is not null) throw new IOException($"Ya existe {existing}; use otro --out (no se sobreescribe).");
        var utf8 = new UTF8Encoding(false);
        WriteNew(files[0], ToJsonl(result.Records), utf8);
        WriteNew(files[1], ToCsv(result.Records), utf8);
        WriteNew(files[2], string.Concat(result.RequestLog.Select(e => JsonSerializer.Serialize(e, Json) + "\n")), utf8);
    }

    /// <summary>Escribe solo requests.jsonl (cuando el inventario abortó tras hacer peticiones).</summary>
    public static void WriteRequestLog(string dir, IReadOnlyList<RequestLogEntry> log)
    {
        Directory.CreateDirectory(dir);
        WriteNew(Path.Combine(dir, "requests.jsonl"), string.Concat(log.Select(e => JsonSerializer.Serialize(e, Json) + "\n")), new UTF8Encoding(false));
    }

    private static void WriteNew(string path, string content, Encoding enc)
    {
        using var fs = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        using var w = new StreamWriter(fs, enc);
        w.Write(content);
    }
}
