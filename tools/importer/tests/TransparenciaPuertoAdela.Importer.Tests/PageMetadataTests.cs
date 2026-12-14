using System.IO.Compression;
using System.Text;

namespace TransparenciaPuertoAdela.Importer.Tests;

public class PageMetadataTests
{
    private static readonly Uri Page = new("https://x.gov.py/2024/05/02/entrada/");
    private const string File = "https://x.gov.py/wp-content/uploads/2024/05/foto-1.jpg";

    [Fact]
    public void Finds_anchor_with_text_heading_and_time()
    {
        var html = "<article><h2>Rendición de cuentas</h2><time datetime=\"2024-05-02T10:00:00-04:00\">2 mayo</time>" +
                   "<a href=\"/wp-content/uploads/2024/05/foto-1.jpg\">Informe Enero 2024</a></article>";
        var m = Assert.Single(PageMetadataExtractor.Extract(html, Page, File));
        Assert.Equal("exacto", m.Match);
        Assert.Equal("Informe Enero 2024", m.LinkText);
        Assert.Equal("Rendición de cuentas", m.Heading);
        Assert.Equal("2024-05-02T10:00:00-04:00", m.Fecha);
        var r = MetadataResolver.Resolve([m], "foto-1");
        Assert.Equal("link_text", r.Fuente);
        Assert.Equal("Enero 2024", r.PeriodoDocumento);
    }

    [Fact]
    public void Matches_size_variant_img_inside_anchor_and_ignores_script_and_comments()
    {
        var html = "<script>var a='<a href=\"" + File + "\">falso</a>';</script><!-- <a href=\"" + File + "\">c</a> -->" +
                   "<h3>Entrega de kits</h3><a href=\"/otra/\"><img src=\"/wp-content/uploads/2024/05/foto-1-250x175.jpg\" alt=\"foto-1.jpg\"></a>";
        var ms = PageMetadataExtractor.Extract(html, Page, File);
        var m = Assert.Single(ms);
        Assert.Equal("variante_de_tamano", m.Match);
        var r = MetadataResolver.Resolve(ms, "foto-1");
        Assert.Equal("encabezado", r.Fuente); // alt que es nombre de archivo no sirve
        Assert.Equal("Entrega de kits", r.Titulo);
        Assert.Null(r.FechaPublicacionPagina);
        Assert.Null(r.PeriodoDocumento);
    }

    [Fact]
    public void Meta_date_only_on_post_pages_and_no_match_gives_nulls()
    {
        var html = "<meta property=\"article:published_time\" content=\"2024-05-02T00:00:00+00:00\"><img src=\"" + File + "\">";
        Assert.Equal("meta_article_published_time", Assert.Single(PageMetadataExtractor.Extract(html, Page, File)).FechaFuente);
        Assert.Null(Assert.Single(PageMetadataExtractor.Extract(html, new Uri("https://x.gov.py/"), File)).Fecha);
        var none = MetadataResolver.Resolve([], "foto-1");
        Assert.Null(none.Titulo); Assert.Null(none.Fuente);
    }

    [Fact]
    public void Generic_link_text_is_not_a_title() =>
        Assert.Null(MetadataResolver.Resolve([new PageMatch("p", "exacto", "Descargar", null, null, null, null)], "x").Titulo);

    [Fact]
    public async Task Regression_double_dot_in_filename_is_not_path_traversal()
    {
        Assert.True(ZipInventoryRunner.IsSafeName("archivos/ab/RESOLUCIONES..pdf"));
        Assert.False(ZipInventoryRunner.IsSafeName("archivos/../x"));
        var dir = Path.Combine(Path.GetTempPath(), "zipinv-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "t.zip");
            using (var fs = new FileStream(path, FileMode.Create))
            using (var z = new ZipArchive(fs, ZipArchiveMode.Create))
            {
                void Add(string n, string c) { using var w = new StreamWriter(z.CreateEntry(n).Open(), new UTF8Encoding(false)); w.Write(c); }
                Add("inventario.csv", "url,ruta,bytes,sha256,title,anio_publicacion,secciones\nhttps://x.gov.py/wp-content/uploads/2023/07/Mi-foto.jpg,archivos/a/R..jpg,1,,,,[]\n");
                Add("archivos/a/R..jpg", "x");
            }
            var ev = new Dictionary<string, IReadOnlyList<PageMatch>> { ["https://x.gov.py/wp-content/uploads/2023/07/Mi-foto.jpg"] = [new PageMatch("p", "exacto", null, null, "Entrega de kits", "2023-07-01", "time")] };
            var r = await ZipInventoryRunner.RunAsync(path, ev);
            var row = Assert.Single(r.Rows);
            Assert.NotNull(row.Sha256Calculado);
            Assert.Equal("2023-07", row.FechaSubidaWp);
            Assert.Equal("Entrega de kits", row.TituloRecuperado);
            Assert.Equal("encabezado", row.FuenteTitulo);
            Assert.True(row.NeedsReview);
            Assert.Equal("titulo heredado de la entrada que contiene la imagen", row.MotivoRevision);
            Assert.Null(row.AnioPublicacion);
            var ev2 = new Dictionary<string, IReadOnlyList<PageMatch>> { ["https://x.gov.py/wp-content/uploads/2023/07/Mi-foto.jpg"] = [new PageMatch("p", "exacto", "Kits entregados", null, "Otro", null, null)] };
            var rl = Assert.Single((await ZipInventoryRunner.RunAsync(path, ev2)).Rows);
            Assert.Equal("link_text", rl.FuenteTitulo);
            Assert.False(rl.NeedsReview);
            Assert.Null(rl.MotivoRevision);
            var noEv = Assert.Single((await ZipInventoryRunner.RunAsync(path)).Rows);
            Assert.True(noEv.NeedsReview);
            Assert.Equal("Mi-foto", noEv.TituloProvisorio);
            Assert.Equal("sin titulo/fecha en portal original", noEv.MotivoRevision);
        }
        finally { Directory.Delete(dir, true); }
    }
}
