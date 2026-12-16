using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace TransparenciaPuertoAdela.Importer;

/// <summary>zip-inventory --zip &lt;ruta&gt; --out &lt;dir&gt; [--page-url &lt;url&gt; --site-manifest &lt;manifest.jsonl&gt;]. Solo lectura del zip; sin red.</summary>
public static class ZipInventoryCli
{
    private const string Usage = "Uso: zip-inventory --zip <ruta.zip> --out <dir> [--page-url <url> --site-manifest <manifest.jsonl>] [--evidence <evidencia.json>]";

    public static async Task<int> RunAsync(string[] args)
    {
        string? zip = null, outDir = null, page = null, site = null, evidence = null;
        for (var i = 1; i < args.Length; i++)
        {
            if (i + 1 >= args.Length) return Fail($"Falta valor para {args[i]}");
            switch (args[i])
            {
                case "--zip": zip = args[++i]; break;
                case "--out": outDir = args[++i]; break;
                case "--page-url": page = args[++i]; break;
                case "--site-manifest": site = args[++i]; break;
                case "--evidence": evidence = args[++i]; break;
                default: return Fail($"Opción desconocida: {args[i]}");
            }
        }
        if (zip is null || outDir is null) return Fail("--zip y --out son obligatorios");
        if ((page is null) != (site is null)) return Fail("--page-url y --site-manifest van juntos");
        if (!File.Exists(zip)) return Fail("El zip no existe");
        try
        {
            var result = await ZipInventoryRunner.RunAsync(zip, evidence is null ? null : MetadataEvidence.Load(evidence));
            ZipInventoryWriter.WriteAll(outDir, result);
            Console.WriteLine(JsonSerializer.Serialize(result.Summary, new JsonSerializerOptions { WriteIndented = true }));
            if (page is not null && site is not null)
            {
                var cross = await ZipSiteCrossCheck.RunAsync(zip, page, site);
                var json = JsonSerializer.Serialize(cross, new JsonSerializerOptions { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
                var path = Path.Combine(outDir, "cruce-url.json");
                using (var fs = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var w = new StreamWriter(fs, new UTF8Encoding(false))) w.Write(json);
                Console.WriteLine($"Cruce: zip={cross.UrlsZipParaLaPagina} sitio={cross.UrlsSitioParaLaPagina} ambos={cross.Cruce.EnAmbos} soloZip={cross.Cruce.SoloEnZip.Count} soloSitio={cross.Cruce.SoloEnSitio.Count}");
            }
            Console.WriteLine($"Manifiestos escritos en: {Path.GetFullPath(outDir)}");
            return 0;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or JsonException)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            return 1;
        }
    }

    private static int Fail(string m) { Console.Error.WriteLine($"Error: {m}"); Console.Error.WriteLine(Usage); return 2; }
}
