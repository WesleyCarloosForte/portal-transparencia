using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace TransparenciaPuertoAdela.Importer.Tests;

public class ZipInventoryTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "zipinv-" + Guid.NewGuid().ToString("N"));
    public ZipInventoryTests() => Directory.CreateDirectory(_dir);
    public void Dispose() => Directory.Delete(_dir, true);

    private static string Sha(string s) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(s)));

    private string MakeZip(string inventoryCsv, params (string Name, string Content)[] files)
    {
        var path = Path.Combine(_dir, "t.zip");
        using var fs = new FileStream(path, FileMode.Create);
        using var z = new ZipArchive(fs, ZipArchiveMode.Create);
        void Add(string n, string c) { var e = z.CreateEntry(n, CompressionLevel.NoCompression); using var w = new StreamWriter(e.Open(), new UTF8Encoding(false)); w.Write(c); }
        Add("inventario.csv", inventoryCsv);
        foreach (var (n, c) in files) Add(n, c);
        return path;
    }

    private const string Head = "url,ruta,ruta_canonica,bytes,sha256,title,published_at,anio_publicacion,attachment_page,secciones,paginas,error\n";

    [Fact]
    public async Task Detects_match_mismatch_duplicates_missing_and_nulls()
    {
        var csv = Head +
            $"https://x.gov.py/a.pdf,archivos/aa/a.pdf,archivos/aa/a.pdf,1,{Sha("A")},Titulo A,,2024,,\"[\"\"nominas\"\"]\",[],\n" +
            $"https://x.gov.py/b.pdf,archivos/bb/b.pdf,archivos/bb/b.pdf,1,{Sha("A")},,,,,[],[],\n" +
            $"https://x.gov.py/c.pdf,archivos/cc/c.pdf,archivos/cc/c.pdf,1,{new string('0', 64)},C,,2020,,[],[],\n" +
            "https://x.gov.py/d.pdf,archivos/dd/d.pdf,archivos/dd/d.pdf,1,,D,,,,[],[],\n" +
            $"https://x.gov.py/e.pdf,archivos/ee/e.pdf,archivos/ee/e.pdf,1,{Sha("E")},E,,2021,,[],[],\n";
        var zip = MakeZip(csv, ("archivos/aa/a.pdf", "A"), ("archivos/bb/b.pdf", "A"), ("archivos/cc/c.pdf", "C"), ("archivos/dd/d.pdf", "D"), ("archivos/zz/z.pdf", "Z"));
        var r = await ZipInventoryRunner.RunAsync(zip);
        var s = r.Summary;
        Assert.Equal(5, s.FilasInventario);
        Assert.Equal(4, s.ArchivosHasheados);
        Assert.Equal(2, s.HashCoincide);
        Assert.Equal(1, s.HashDiscrepante);
        Assert.Equal(1, s.HashDeclaradoVacio);
        Assert.Equal(1, s.ArchivosFaltantesEnZip);
        Assert.Equal(1, s.GruposDuplicados);
        Assert.Equal(2, s.FilasEnGruposDuplicados);
        Assert.Equal(["archivos/zz/z.pdf"], r.EntradasFueraDeInventario);
        Assert.Equal(1, s.SinTitulo);
        Assert.Equal(2, s.SinAnio);
        Assert.Equal("nominas", r.Rows[0].Seccion);
        Assert.Null(r.Rows[1].AnioPublicacion);
        Assert.False(r.Rows[2].Coincide);
        Assert.False(r.Rows[3].Coincide);
        Assert.Equal("faltante_en_zip", r.Rows[4].Estado);
        Assert.Equal(r.Rows[0].GrupoDuplicado, r.Rows[1].GrupoDuplicado);
    }

    [Fact]
    public async Task Rejects_unsafe_paths_without_reading()
    {
        var csv = Head + "https://x/a,archivos/../inventario.csv,,1,,,,,,[],[],\n";
        var r = await ZipInventoryRunner.RunAsync(MakeZip(csv));
        Assert.Null(r.Rows[0].Sha256Calculado);
        Assert.Equal("faltante_en_zip", r.Rows[0].Estado);
    }

    [Fact]
    public void Writer_neutralizes_formulas_and_uses_si_no()
    {
        var row = new ZipInventoryRow("archivos/a/=x.pdf", "https://x/", 1, 1, "ab", "ab", true, null, null, null, "=HYPERLINK(\"x\")", null);
        var csv = ZipInventoryWriter.ToCsv([row]);
        Assert.Contains("'=HYPERLINK", csv);
        Assert.Contains(",si,", csv);
    }

    [Fact]
    public void CsvReader_handles_quotes_newlines_and_bom()
    {
        var rows = CsvReader.ParseWithHeader("﻿a,b\r\n\"x,1\",\"li\nne \"\"q\"\"\"\r\n,\r\n");
        Assert.Equal(2, rows.Count);
        Assert.Equal("x,1", rows[0]["a"]);
        Assert.Equal("li\nne \"q\"", rows[0]["b"]);
        Assert.Equal("", rows[1]["a"]);
    }

    [Fact]
    public void CrossCheck_reports_both_directions_and_pages()
    {
        var csv = Head +
            "https://x.gov.py/f/a.pdf,r,r,1,,,,,,[],\"[{\"\"url\"\": \"\"https://x.gov.py/p/\"\", \"\"titulo\"\": \"\"P\"\"}]\",\n" +
            "https://x.gov.py/f/b.pdf,r,r,1,,,,,,[],\"[{\"\"url\"\": \"\"https://x.gov.py/p/\"\", \"\"titulo\"\": \"\"P\"\"}, {\"\"url\"\": \"\"https://x.gov.py/otra/\"\", \"\"titulo\"\": \"\"O\"\"}]\",\n" +
            "https://x.gov.py/f/c.pdf,r,r,1,,,,,,[],\"[{\"\"url\"\": \"\"https://x.gov.py/otra/\"\", \"\"titulo\"\": \"\"O\"\"}]\",\n";
        var r = ZipSiteCrossCheck.Compute(csv, ["https://x.gov.py/p/", "https://x.gov.py/sin-archivos/"], "https://x.gov.py/p/",
            [("https://x.gov.py/p/", "https://X.gov.py/f/a.pdf#frag"), ("https://x.gov.py/p/", "https://x.gov.py/f/nuevo.pdf"), ("https://x.gov.py/otra/", "https://x.gov.py/f/c.pdf")]);
        Assert.True(r.PageInPaginasJson);
        Assert.Equal(2, r.UrlsZipParaLaPagina);
        Assert.Equal(1, r.Cruce.EnAmbos);
        Assert.Equal(["https://x.gov.py/f/b.pdf"], r.Cruce.SoloEnZip);
        Assert.Equal(["https://x.gov.py/f/nuevo.pdf"], r.Cruce.SoloEnSitio);
        Assert.Equal(["https://x.gov.py/otra/"], r.PaginasInventarioFueraDePaginasJson);
        Assert.Equal(["https://x.gov.py/sin-archivos/"], r.PaginasJsonSinArchivosEnInventario);
    }

    [Fact]
    public async Task Regresion_omits_wp_thumbnails_and_plugin_assets_without_polluting_outside()
    {
        var csv = Head +
            $"https://x.gov.py/wp-content/uploads/foto.jpg,archivos/aa/foto.jpg,archivos/aa/foto.jpg,1,{Sha("ORIG")},Foto,,2025,,[],[],\n" +
            $"https://x.gov.py/wp-content/uploads/foto-250x175.jpg,archivos/bb/foto-250x175.jpg,archivos/bb/foto-250x175.jpg,1,{Sha("THUMB")},Thumb,,2025,,[],[],\n" +
            $"https://x.gov.py/wp-content/plugins/wpforms-lite/assets/images/submit-spin.svg,archivos/cc/submit-spin.svg,archivos/cc/submit-spin.svg,1,{Sha("SPIN")},Spin,,2025,,[],[],\n";
        var zip = MakeZip(
            csv,
            ("archivos/aa/foto.jpg", "ORIG"),
            ("archivos/bb/foto-250x175.jpg", "THUMB"),
            ("archivos/cc/submit-spin.svg", "SPIN"),
            ("archivos/dd/extra-1024x768.png", "EXTRA_THUMB"));

        var r = await ZipInventoryRunner.RunAsync(zip);

        Assert.Equal(2, r.Summary.Omitidos);
        Assert.Single(r.Rows);
        Assert.True(r.Rows[0].Coincide);
        Assert.Empty(r.EntradasFueraDeInventario);
    }
}
