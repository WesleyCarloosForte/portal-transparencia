using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace TransparenciaPuertoAdela.Importer;

public static class ZipInventoryWriter
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private static readonly string[] Columns =
    [
        "ruta_en_zip", "url_origen", "bytes_declarados", "bytes_calculados", "sha256_calculado", "sha256_declarado",
        "coincide", "grupo_duplicado", "seccion", "anio_publicacion", "titulo", "estado",
        "titulo_provisorio", "needs_review", "motivo_revision", "fecha_subida_wp", "titulo_recuperado", "fuente_titulo",
        "fecha_publicacion_pagina", "periodo_documento"
    ];

    public static string ToCsv(IEnumerable<ZipInventoryRow> rows)
    {
        var sb = new StringBuilder(string.Join(',', Columns)).Append("\r\n");
        foreach (var r in rows)
        {
            string?[] c = [r.RutaEnZip, r.UrlOrigen, r.BytesDeclarados?.ToString(), r.BytesCalculados?.ToString(), r.Sha256Calculado,
                r.Sha256Declarado, r.Coincide ? "si" : "no", r.GrupoDuplicado, r.Seccion, r.AnioPublicacion, r.Titulo, r.Estado,
                r.TituloProvisorio, r.NeedsReview ? "true" : "false", r.MotivoRevision, r.FechaSubidaWp, r.TituloRecuperado, r.FuenteTitulo,
                r.FechaPublicacionPagina, r.PeriodoDocumento];
            sb.Append(string.Join(',', c.Select(ManifestWriter.Escape))).Append("\r\n");
        }
        return sb.ToString();
    }

    public static string ToJson(ZipInventoryResult result) => JsonSerializer.Serialize(new
    {
        resumen = result.Summary,
        entradas_fuera_de_inventario = result.EntradasFueraDeInventario,
        filas = result.Rows.Select(r => new
        {
            ruta_en_zip = r.RutaEnZip, url_origen = r.UrlOrigen, bytes_declarados = r.BytesDeclarados, bytes_calculados = r.BytesCalculados,
            sha256_calculado = r.Sha256Calculado, sha256_declarado = r.Sha256Declarado, coincide = r.Coincide ? "si" : "no",
            grupo_duplicado = r.GrupoDuplicado, seccion = r.Seccion, anio_publicacion = r.AnioPublicacion, titulo = r.Titulo, estado = r.Estado,
            titulo_provisorio = r.TituloProvisorio, needs_review = r.NeedsReview, motivo_revision = r.MotivoRevision, fecha_subida_wp = r.FechaSubidaWp,
            titulo_recuperado = r.TituloRecuperado, fuente_titulo = r.FuenteTitulo, fecha_publicacion_pagina = r.FechaPublicacionPagina, periodo_documento = r.PeriodoDocumento
        })
    }, Json);

    /// <summary>Escribe manifiesto-zip.csv, manifiesto-zip.json y resumen-zip.json sin sobreescribir.</summary>
    public static void WriteAll(string dir, ZipInventoryResult result)
    {
        Directory.CreateDirectory(dir);
        var utf8 = new UTF8Encoding(false);
        var files = new (string Name, string Content)[]
        {
            ("manifiesto-zip.csv", ToCsv(result.Rows)),
            ("manifiesto-zip.json", ToJson(result)),
            ("resumen-zip.json", JsonSerializer.Serialize(result.Summary, Json)),
        };
        var existing = files.Select(f => Path.Combine(dir, f.Name)).FirstOrDefault(File.Exists);
        if (existing is not null) throw new IOException($"Ya existe {existing}; use otro --out (no se sobreescribe).");
        foreach (var (name, content) in files)
        {
            using var fs = new FileStream(Path.Combine(dir, name), FileMode.CreateNew, FileAccess.Write, FileShare.None);
            using var w = new StreamWriter(fs, utf8);
            w.Write(content);
        }
    }
}
