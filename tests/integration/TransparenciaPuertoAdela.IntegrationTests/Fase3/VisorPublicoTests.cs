using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.Json;

namespace TransparenciaPuertoAdela.IntegrationTests.Fase3;

/// <summary>Visor publico (F3-VISOR-BE): ver/descargar, Range, cabeceras, 404 de no publicados, subida de pptx/mp4/svg y CSV paginado.</summary>
public class VisorPublicoTests(PortalFactory fabrica) : IClassFixture<PortalFactory>
{
    private const string CspSvg = "default-src 'none'; style-src 'unsafe-inline'; sandbox; frame-ancestors 'none'";

    private static byte[] Pdf() => Encoding.ASCII.GetBytes("%PDF-1.4\n" + new string('x', 4000) + "\n%%EOF\n");

    private static byte[] Mp4()
    {
        var b = new byte[120_000];
        b[3] = 24;
        "ftypisom"u8.CopyTo(b.AsSpan(4));
        new Random(7).NextBytes(b.AsSpan(24));
        return b;
    }

    private static byte[] Svg() => Encoding.UTF8.GetBytes(
        "<?xml version=\"1.0\"?><svg xmlns=\"http://www.w3.org/2000/svg\" width=\"10\" height=\"10\"><rect width=\"5\" height=\"5\"/></svg>");

    private static byte[] Pptx(bool conMacro = false)
    {
        using var ms = new MemoryStream();
        using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true))
        {
            foreach (var (n, c) in new Dictionary<string, string>
            {
                ["[Content_Types].xml"] = "<Types/>",
                ["ppt/presentation.xml"] = "<p:presentation/>",
                ["ppt/vbaProject.bin"] = "x",
            })
            {
                if (n.Contains("vba") && !conMacro)
                {
                    continue;
                }

                using var w = z.CreateEntry(n).Open();
                w.Write(Encoding.UTF8.GetBytes(c));
            }
        }

        return ms.ToArray();
    }

    private static string Url(Guid pub, Guid arch, string accion = "descargar", string consulta = "") =>
        $"/api/publico/publicaciones/{pub}/archivos/{arch}/{accion}{consulta}";

    [Theory]
    [InlineData("pdf", "application/pdf", "frame-ancestors 'none'")]
    [InlineData("svg", "image/svg+xml", CspSvg)]
    [InlineData("mp4", "video/mp4", "frame-ancestors 'none'")]
    public async Task Inline_y_attachment_con_cabeceras_seguras_y_bytes_identicos(string ext, string mime, string csp)
    {
        using var editor = await Ayudas.EditorAsync(fabrica);
        using var anonimo = new ClienteApi(fabrica);
        var bytes = ext switch { "pdf" => Pdf(), "svg" => Svg(), _ => Mp4() };
        var (pub, arch) = await Ayudas.PublicadaConArchivoAsync(editor, $"Visor {ext}", bytes, $"documento.{ext}");

        // Por defecto (enlaces actuales): attachment.
        var porDefecto = await anonimo.GetAsync(Url(pub, arch));
        Assert.Equal(HttpStatusCode.OK, porDefecto.StatusCode);
        Assert.Equal("attachment", porDefecto.Content.Headers.ContentDisposition!.DispositionType);
        Assert.Equal(mime, porDefecto.Content.Headers.ContentType!.MediaType);
        Assert.Equal("nosniff", porDefecto.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal(bytes, await porDefecto.Content.ReadAsByteArrayAsync());

        var expl = await anonimo.GetAsync(Url(pub, arch, consulta: "?disposicion=attachment"));
        Assert.Equal("attachment", expl.Content.Headers.ContentDisposition!.DispositionType);

        var inline = await anonimo.GetAsync(Url(pub, arch, consulta: "?disposicion=inline"));
        Assert.Equal(HttpStatusCode.OK, inline.StatusCode);
        Assert.Equal("inline", inline.Content.Headers.ContentDisposition!.DispositionType);
        Assert.Equal(mime, inline.Content.Headers.ContentType!.MediaType);
        Assert.Equal("nosniff", inline.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", inline.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal(csp, inline.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal("bytes", inline.Headers.GetValues("Accept-Ranges").Single());
        Assert.Equal(bytes, await inline.Content.ReadAsByteArrayAsync());
    }

    [Theory]
    [InlineData("pdf")]
    [InlineData("mp4")]
    public async Task Range_devuelve_206_con_el_tramo_exacto(string ext)
    {
        using var editor = await Ayudas.EditorAsync(fabrica);
        using var anonimo = new ClienteApi(fabrica);
        var bytes = ext == "pdf" ? Pdf() : Mp4();
        var (pub, arch) = await Ayudas.PublicadaConArchivoAsync(editor, $"Rango {ext}", bytes, $"r.{ext}");

        var r = await anonimo.GetConRangoAsync(Url(pub, arch, consulta: "?disposicion=inline"), 100, 199);
        Assert.Equal(HttpStatusCode.PartialContent, r.StatusCode);
        Assert.Equal($"bytes 100-199/{bytes.Length}", r.Content.Headers.ContentRange!.ToString());
        Assert.Equal(bytes[100..200], await r.Content.ReadAsByteArrayAsync());
        Assert.Equal("inline", r.Content.Headers.ContentDisposition!.DispositionType);

        var fuera = await anonimo.GetConRangoAsync(Url(pub, arch), bytes.Length + 10, bytes.Length + 20);
        Assert.Equal(HttpStatusCode.RequestedRangeNotSatisfiable, fuera.StatusCode);
    }

    [Fact]
    public async Task Pptx_se_sube_se_publica_y_aunque_se_pida_inline_siempre_es_attachment()
    {
        using var editor = await Ayudas.EditorAsync(fabrica);
        using var anonimo = new ClienteApi(fabrica);
        var bytes = Pptx();
        var (pub, arch) = await Ayudas.PublicadaConArchivoAsync(editor, "Presentacion", bytes, "charla.pptx");

        var r = await anonimo.GetAsync(Url(pub, arch, consulta: "?disposicion=inline"));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal("attachment", r.Content.Headers.ContentDisposition!.DispositionType);
        Assert.Equal("application/vnd.openxmlformats-officedocument.presentationml.presentation", r.Content.Headers.ContentType!.MediaType);
        Assert.Equal(bytes, await r.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Disposicion_desconocida_es_400_y_no_publicados_o_inexistentes_son_404_en_los_tres_accesos()
    {
        using var editor = await Ayudas.EditorAsync(fabrica);
        using var anonimo = new ClienteApi(fabrica);
        var m = await Ayudas.ModuloAsync(editor);
        var a = await Ayudas.SubirOkAsync(editor, Pdf(), "p.pdf");
        var arch = a.GetProperty("id").GetGuid();
        var csv = await Ayudas.SubirOkAsync(editor, Ayudas.CsvNomina(Guid.NewGuid().ToString("N")), "n.csv");
        var archCsv = csv.GetProperty("id").GetGuid();
        var f = await Ayudas.CrearFichaAsync(editor, "Borrador visor", m.GetProperty("id").GetGuid(), arch);
        var pub = f.GetProperty("id").GetGuid();

        async Task AssertTodos404(string etiqueta)
        {
            foreach (var u in new[]
            {
                Url(pub, arch), Url(pub, arch, consulta: "?disposicion=inline"), Url(pub, arch, "csv"),
                Url(pub, archCsv, "csv"), Url(Guid.NewGuid(), Guid.NewGuid()), Url(Guid.NewGuid(), Guid.NewGuid(), "csv"),
            })
            {
                Assert.True((await anonimo.GetAsync(u)).StatusCode == HttpStatusCode.NotFound, $"{etiqueta}: {u}");
            }
        }

        await AssertTodos404("borrador");
        f = await Ayudas.TransicionAsync(editor, f, "enviar-revision");
        await AssertTodos404("en revision");
        f = await Ayudas.TransicionAsync(editor, f, "aprobar");
        await AssertTodos404("aprobada sin publicar");
        f = await Ayudas.TransicionAsync(editor, f, "publicar");

        Assert.Equal(HttpStatusCode.OK, (await anonimo.GetAsync(Url(pub, arch, consulta: "?disposicion=inline"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await anonimo.GetAsync(Url(pub, arch, consulta: "?disposicion=otra"))).StatusCode);
        // Un archivo que no es de la ficha publicada sigue siendo 404.
        Assert.Equal(HttpStatusCode.NotFound, (await anonimo.GetAsync(Url(pub, archCsv))).StatusCode);

        var archivar = await editor.PostAsync($"/api/admin/publicaciones/{pub}/archivar",
            new { versionEsperada = f.GetProperty("tokenConcurrencia").GetInt32() });
        Assert.Equal(HttpStatusCode.OK, archivar.StatusCode);
        await AssertTodos404("retirada");
    }

    [Fact]
    public async Task Csv_publico_pagina_en_utf8_con_total_y_valores_tal_cual()
    {
        using var editor = await Ayudas.EditorAsync(fabrica);
        using var anonimo = new ClienteApi(fabrica);
        var sb = new StringBuilder("NOMBRE;CEDULA;OBSERVACION;MONTO\n");
        for (var i = 1; i <= 120; i++)
        {
            sb.Append($"Persona Ñandú {i};{i * 1111:N0};\"con; punto y coma\";{i}\n");
        }

        var (pub, arch) = await Ayudas.PublicadaConArchivoAsync(editor, "Csv utf8", new UTF8Encoding(false).GetBytes(sb.ToString()), "p.csv");

        var p1 = await (await anonimo.GetAsync(Url(pub, arch, "csv"))).LeerAsync();
        Assert.Equal(1, p1.GetProperty("pagina").GetInt32());
        Assert.Equal(50, p1.GetProperty("tamano").GetInt32());
        Assert.Equal(120, p1.GetProperty("totalFilas").GetInt32());
        Assert.Equal(3, p1.GetProperty("totalPaginas").GetInt32());
        Assert.Equal("utf-8", p1.GetProperty("codificacion").GetString());
        Assert.Equal(";", p1.GetProperty("separador").GetString());
        Assert.Equal(["NOMBRE", "CEDULA", "OBSERVACION", "MONTO"], p1.GetProperty("encabezados").EnumerateArray().Select(x => x.GetString()));
        Assert.Equal(50, p1.GetProperty("filas").GetArrayLength());
        Assert.Equal("Persona Ñandú 1", p1.GetProperty("filas")[0][0].GetString());
        Assert.Equal("con; punto y coma", p1.GetProperty("filas")[0][2].GetString());

        var p3 = await (await anonimo.GetAsync(Url(pub, arch, "csv", "?pagina=3&tamano=50"))).LeerAsync();
        Assert.Equal(20, p3.GetProperty("filas").GetArrayLength());
        Assert.Equal("Persona Ñandú 101", p3.GetProperty("filas")[0][0].GetString());

        var vacia = await (await anonimo.GetAsync(Url(pub, arch, "csv", "?pagina=9&tamano=50"))).LeerAsync();
        Assert.Equal(0, vacia.GetProperty("filas").GetArrayLength());

        foreach (var mala in new[] { "?pagina=0", "?tamano=0", "?tamano=201" })
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await anonimo.GetAsync(Url(pub, arch, "csv", mala))).StatusCode);
        }

        // Inline de CSV: texto con charset declarado.
        var inline = await anonimo.GetAsync(Url(pub, arch, consulta: "?disposicion=inline"));
        Assert.Equal("inline", inline.Content.Headers.ContentDisposition!.DispositionType);
        Assert.Equal("text/csv", inline.Content.Headers.ContentType!.MediaType);
        Assert.Equal("utf-8", inline.Content.Headers.ContentType.CharSet);
    }

    [Fact]
    public async Task Csv_publico_windows_1252_y_coma_se_decodifican_bien()
    {
        using var editor = await Ayudas.EditorAsync(fabrica);
        using var anonimo = new ClienteApi(fabrica);
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var bytes = Encoding.GetEncoding(1252).GetBytes("NOMBRE,OBSERVACIÓN\nJosé Peña,ñandú ñe'ẽ\nMaría Núñez,ok\n".Replace("ẽ", "e"));
        var campos = new Dictionary<string, string> { ["codificacion"] = "windows-1252", ["confirmarCodificacion"] = "true" };
        var (pub, arch) = await Ayudas.PublicadaConArchivoAsync(editor, "Csv win1252", bytes, "w.csv", campos);

        var p = await (await anonimo.GetAsync(Url(pub, arch, "csv"))).LeerAsync();
        Assert.Equal("windows-1252", p.GetProperty("codificacion").GetString());
        Assert.Equal(",", p.GetProperty("separador").GetString());
        Assert.Equal("OBSERVACIÓN", p.GetProperty("encabezados")[1].GetString());
        Assert.Equal("José Peña", p.GetProperty("filas")[0][0].GetString());
        Assert.Equal("ñandú ñe'e", p.GetProperty("filas")[0][1].GetString());
        Assert.Equal(2, p.GetProperty("totalFilas").GetInt32());

        var inline = await anonimo.GetAsync(Url(pub, arch, consulta: "?disposicion=inline"));
        Assert.Equal("windows-1252", inline.Content.Headers.ContentType!.CharSet);
        Assert.Equal(bytes, await inline.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Vista_csv_de_un_archivo_que_no_es_csv_da_400()
    {
        using var editor = await Ayudas.EditorAsync(fabrica);
        using var anonimo = new ClienteApi(fabrica);
        var (pub, arch) = await Ayudas.PublicadaConArchivoAsync(editor, "Pdf sin vista csv", Pdf(), "x.pdf");
        Assert.Equal(HttpStatusCode.BadRequest, (await anonimo.GetAsync(Url(pub, arch, "csv"))).StatusCode);
    }

    [Fact]
    public async Task Subida_rechaza_contenido_activo_macros_y_firmas_falsas_con_archivo_invalido()
    {
        using var editor = await Ayudas.EditorAsync(fabrica);
        var casos = new (byte[] Bytes, string Nombre)[]
        {
            (Encoding.UTF8.GetBytes("<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>"), "a.svg"),
            (Encoding.UTF8.GetBytes("<svg xmlns=\"http://www.w3.org/2000/svg\" onload=\"x()\"/>"), "b.svg"),
            (Encoding.UTF8.GetBytes("<!DOCTYPE svg [<!ENTITY x \"y\">]><svg xmlns=\"http://www.w3.org/2000/svg\">&x;</svg>"), "c.svg"),
            (Pptx(conMacro: true), "d.pptx"),
            (Encoding.UTF8.GetBytes("esto no es un video"), "e.mp4"),
            (Svg(), "f.mp4"),
            (Mp4(), "g.svg"),
        };

        foreach (var (bytes, nombre) in casos)
        {
            var r = await editor.SubirAsync(bytes, nombre);
            Assert.True(r.StatusCode == HttpStatusCode.BadRequest, nombre);
            Assert.Equal("archivo_invalido", (await r.LeerAsync()).GetProperty("codigo").GetString());
        }
    }
}
