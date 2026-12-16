using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Npgsql;
using Xunit.Abstractions;

namespace TransparenciaPuertoAdela.IntegrationTests.Fase3;

/// <summary>
/// Pruebas de integracion sobre el archivo ZIP real de nominas (Decision D8 + actualizacion de catalogo completo).
/// Nunca extrae archivos al disco.
/// </summary>
public sealed class NominasRealesZipTests(PortalFactory fabrica, ITestOutputHelper salida) : IClassFixture<PortalFactory>
{
    private const long TamanoMaximoBytes = 200L * 1024 * 1024;
    private const string VariableZip = "NOMINAS_ZIP_PATH";
    private static readonly HashSet<string> FormatosAdmitidos = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".csv", ".xls", ".xlsx", ".png", ".jpg", ".jpeg", ".pptx", ".mp4", ".svg",
    };

    [Fact]
    public async Task Todas_las_planillas_sicca_reales_se_suben_y_tienen_vista_previa()
    {
        var rutaZip = ObtenerRutaZip();
        if (rutaZip is null)
        {
            return;
        }

        using var zip = ZipFile.OpenRead(rutaZip);
        var (csvs, _, _) = SeleccionarYValidarEntradas(zip);

        using var editor = await Ayudas.EditorAsync(fabrica);
        var confirmadosWin1252 = 0;

        for (var i = 0; i < csvs.Count; i++)
        {
            var entrada = csvs[i];
            var bytes = LeerBytes(entrada);
            var (dto, requirioConfirmacion) = await SubirCsvConConfirmacionAsync(editor, bytes, entrada.Name, i + 1);
            if (requirioConfirmacion)
            {
                confirmadosWin1252++;
            }

            var archivoId = dto.GetProperty("id").GetGuid();
            var shaEsperado = Convert.ToHexStringLower(SHA256.HashData(bytes));
            Assert.Equal(shaEsperado, dto.GetProperty("sha256").GetString());

            var respVp = await editor.GetAsync($"/api/admin/archivos/{archivoId}/vista-previa");
            Assert.True(respVp.StatusCode == HttpStatusCode.OK,
                $"Vista previa fallo para {entrada.FullName}: HTTP {(int)respVp.StatusCode}.");

            var vp = await respVp.LeerAsync();
            Assert.True(vp.GetProperty("encabezado").GetArrayLength() > 0,
                $"La planilla {entrada.FullName} no devolvio encabezados en vista previa.");
            Assert.True(vp.GetProperty("filas").GetArrayLength() > 0,
                $"La planilla {entrada.FullName} no devolvio filas en vista previa.");
        }

        salida.WriteLine(
            $"Planillas SICCA CSV validadas: {csvs.Count} (201 Created + vista-previa OK; confirmadas Windows-1252: {confirmadosWin1252}).");
    }

    [Fact]
    public async Task Todos_los_archivos_admitidos_del_inventario_se_suben_publican_y_descargan_byte_a_byte()
    {
        var rutaZip = ObtenerRutaZip();
        if (rutaZip is null)
        {
            return;
        }

        using var zip = ZipFile.OpenRead(rutaZip);
        var entradaInventario = zip.GetEntry("inventario.json");
        Assert.NotNull(entradaInventario);

        using var docInv = JsonDocument.Parse(LeerBytes(entradaInventario!));
        var rutasInventario = docInv.RootElement
            .EnumerateArray()
            .Select(x => (
                Ruta: x.GetProperty("ruta").GetString() ?? string.Empty,
                Sha256: x.TryGetProperty("sha256", out var s) ? s.GetString() : null))
            .Where(x => x.Ruta.StartsWith("archivos/", StringComparison.OrdinalIgnoreCase)
                        && FormatosAdmitidos.Contains(Path.GetExtension(x.Ruta)))
            .GroupBy(x => x.Ruta, StringComparer.Ordinal)
            .Select(g => g.First())
            .OrderBy(x => x.Ruta, StringComparer.Ordinal)
            .ToList();

        var rutasZip = zip.Entries
            .Where(e => !string.IsNullOrEmpty(e.Name)
                        && !e.FullName.EndsWith('/')
                        && e.FullName.StartsWith("archivos/", StringComparison.OrdinalIgnoreCase)
                        && FormatosAdmitidos.Contains(Path.GetExtension(e.Name)))
            .Select(e => e.FullName)
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToList();

        Assert.Equal(rutasZip, rutasInventario.Select(x => x.Ruta).ToList());

        using var editor = await Ayudas.EditorAsync(fabrica);
        using var anonimo = new ClienteApi(fabrica);

        var respModulo = await anonimo.GetAsync("/api/publico/modulos/nominas");
        Assert.Equal(HttpStatusCode.OK, respModulo.StatusCode);
        var moduloId = (await respModulo.LeerAsync()).GetProperty("id").GetGuid();

        var subidos = new List<(Guid ArchivoId, string Ruta, string Sha256)>();
        var rechazos = new List<string>();
        var csvsConVistaPrevia = 0;

        foreach (var (ruta, shaInventario) in rutasInventario)
        {
            var entrada = zip.GetEntry(ruta);
            Assert.NotNull(entrada);
            var bytes = LeerBytes(entrada!);
            var shaEsperado = Convert.ToHexStringLower(SHA256.HashData(bytes));
            if (!string.IsNullOrWhiteSpace(shaInventario))
            {
                Assert.Equal(shaInventario, shaEsperado);
            }

            var resp = await editor.SubirAsync(bytes, entrada!.Name);
            if (resp.StatusCode == HttpStatusCode.BadRequest)
            {
                var err = await resp.LeerAsync();
                var codigo = err.TryGetProperty("codigo", out var cp) ? cp.GetString() : null;
                if (codigo == "codificacion_no_confirmada")
                {
                    resp = await editor.SubirAsync(bytes, entrada.Name, campos: new Dictionary<string, string>
                    {
                        ["codificacion"] = "windows-1252",
                        ["confirmarCodificacion"] = "true",
                    });
                }
                else
                {
                    rechazos.Add($"{ruta} ({bytes.Length} bytes) -> HTTP {(int)resp.StatusCode}: {FormatearError(err)}");
                    continue;
                }
            }

            if (resp.StatusCode != HttpStatusCode.Created)
            {
                var cuerpo = await resp.Content.ReadAsStringAsync();
                rechazos.Add($"{ruta} ({bytes.Length} bytes) -> HTTP {(int)resp.StatusCode}: {cuerpo}");
                continue;
            }

            var dto = await resp.LeerAsync();
            var archivoId = dto.GetProperty("id").GetGuid();
            Assert.Equal(shaEsperado, dto.GetProperty("sha256").GetString());

            if (Path.GetExtension(ruta).Equals(".csv", StringComparison.OrdinalIgnoreCase))
            {
                var respVp = await editor.GetAsync($"/api/admin/archivos/{archivoId}/vista-previa");
                if (respVp.StatusCode != HttpStatusCode.OK)
                {
                    var cuerpoVp = await respVp.Content.ReadAsStringAsync();
                    rechazos.Add($"{ruta} (vista-previa) -> HTTP {(int)respVp.StatusCode}: {cuerpoVp}");
                    continue;
                }

                var vp = await respVp.LeerAsync();
                if (vp.GetProperty("encabezado").GetArrayLength() == 0 || vp.GetProperty("filas").GetArrayLength() == 0)
                {
                    rechazos.Add($"{ruta} (vista-previa) -> sin encabezados o filas");
                    continue;
                }

                csvsConVistaPrevia++;
            }

            subidos.Add((archivoId, ruta, shaEsperado));
        }

        Assert.True(rechazos.Count == 0,
            $"Se rechazaron {rechazos.Count} de {rutasInventario.Count} archivos reales admitidos:\n" + string.Join("\n", rechazos));
        Assert.Equal(rutasInventario.Count, subidos.Count);

        // Publicar en lotes de hasta 50 adjuntos y verificar descarga publica byte a byte de cada uno.
        const int tamanoLote = 50;
        var verificadosDescarga = 0;
        for (var inicio = 0; inicio < subidos.Count; inicio += tamanoLote)
        {
            var lote = subidos.Skip(inicio).Take(tamanoLote).ToList();
            var marca = $"{inicio / tamanoLote + 1}-{Guid.NewGuid():N}"[..16];
            var solicitud = new
            {
                titulo = $"Archivo publico lote {marca}",
                resumen = "Publicacion de catalogo completo desde ZIP real.",
                referencia = $"CAT-{marca}",
                procedencia = (string?)null,
                tipoDocumento = "nomina",
                dependencia = "Municipalidad de Puerto Adela",
                fechaDocumento = "2026-03-01",
                tipoPeriodo = "eventual",
                anioPeriodo = 2026,
                numeroPeriodo = (int?)null,
                modulosIds = new[] { moduloId },
                archivos = lote.Select((x, idx) => new
                {
                    archivoId = x.ArchivoId,
                    orden = idx + 1,
                    etiqueta = Path.GetFileName(x.Ruta),
                }).ToArray(),
                versionEsperada = (int?)null,
            };

            var respCrear = await editor.PostAsync("/api/admin/publicaciones", solicitud);
            Assert.Equal(HttpStatusCode.Created, respCrear.StatusCode);
            var ficha = await respCrear.LeerAsync();
            var publicacionId = ficha.GetProperty("id").GetGuid();

            ficha = await Ayudas.TransicionAsync(editor, ficha, "enviar-revision");
            ficha = await Ayudas.TransicionAsync(editor, ficha, "aprobar");
            ficha = await Ayudas.TransicionAsync(editor, ficha, "publicar");
            Assert.Equal("published", ficha.GetProperty("estado").GetString());

            foreach (var (archivoId, ruta, shaEsperado) in lote)
            {
                var entrada = zip.GetEntry(ruta)!;
                using var respDescarga = await anonimo.GetAsync($"/api/publico/publicaciones/{publicacionId}/archivos/{archivoId}/descargar");
                Assert.True(await VerificarDescargaDesdeEntradaAsync(respDescarga, entrada, shaEsperado));
                verificadosDescarga++;
            }
        }

        Assert.True(subidos.Count == rutasInventario.Count, "Deben haberse subido todos los archivos reales admitidos del inventario.");

        salida.WriteLine(
            $"Catalogo completo admitido validado: {subidos.Count}/{rutasInventario.Count} subidos (0 rechazados), {csvsConVistaPrevia} CSV con vista previa, {verificadosDescarga} descargas publicas SHA-256 identicas.");
    }

    [Fact]
    public async Task Flujo_vertical_completo_con_csv_ley5189_y_pdf_reales_sin_filtraciones()
    {
        var rutaZip = ObtenerRutaZip();
        if (rutaZip is null)
        {
            return;
        }

        using var zip = ZipFile.OpenRead(rutaZip);
        var (csvs, ley5189, pdfs) = SeleccionarYValidarEntradas(zip);

        var entradaCsv = csvs
            .Where(e => e.Length is > 0 and <= TamanoMaximoBytes)
            .OrderBy(e => e.Length)
            .First();
        var entradaLey = ley5189
            .Where(e => e.Length is > 0 and <= TamanoMaximoBytes)
            .OrderBy(e => e.Length)
            .First();
        var entradaPdf = pdfs
            .Where(e => e.Length is > 0 and <= TamanoMaximoBytes)
            .OrderBy(e => e.Length)
            .First();

        var bytesCsv = LeerBytes(entradaCsv);
        var bytesLey = LeerBytes(entradaLey);
        var bytesPdf = LeerBytes(entradaPdf);

        using var editor = await Ayudas.EditorAsync(fabrica);
        using var anonimo = new ClienteApi(fabrica);

        var respModulo = await anonimo.GetAsync("/api/publico/modulos/nominas");
        Assert.Equal(HttpStatusCode.OK, respModulo.StatusCode);
        var moduloId = (await respModulo.LeerAsync()).GetProperty("id").GetGuid();

        var (dtoCsv, _) = await SubirCsvConConfirmacionAsync(editor, bytesCsv, entradaCsv.Name, 1);
        var dtoLey = await SubirDirectoAsync(editor, bytesLey, entradaLey.Name, "ley-5189");
        var dtoPdf = await SubirDirectoAsync(editor, bytesPdf, entradaPdf.Name, "pdf");

        var adjuntos = new (Guid Id, byte[] Bytes, string Sha256)[]
        {
            (dtoCsv.GetProperty("id").GetGuid(), bytesCsv, Convert.ToHexStringLower(SHA256.HashData(bytesCsv))),
            (dtoLey.GetProperty("id").GetGuid(), bytesLey, Convert.ToHexStringLower(SHA256.HashData(bytesLey))),
            (dtoPdf.GetProperty("id").GetGuid(), bytesPdf, Convert.ToHexStringLower(SHA256.HashData(bytesPdf))),
        };

        var marca = Guid.NewGuid().ToString("N")[..12];
        var titulo = $"Nomina real verificacion {marca}";
        var solicitud = new
        {
            titulo,
            resumen = "Publicacion de verificacion integral con adjuntos reales.",
            referencia = $"VERIF-{marca}",
            procedencia = (string?)null,
            tipoDocumento = "nomina",
            dependencia = "Talento Humano",
            fechaDocumento = "2026-03-01",
            tipoPeriodo = "mensual",
            anioPeriodo = 2026,
            numeroPeriodo = 3,
            modulosIds = new[] { moduloId },
            archivos = new[]
            {
                new { archivoId = adjuntos[0].Id, orden = 1, etiqueta = "Planilla SICCA CSV" },
                new { archivoId = adjuntos[1].Id, orden = 2, etiqueta = "Planilla Ley 5189" },
                new { archivoId = adjuntos[2].Id, orden = 3, etiqueta = "Documento PDF" },
            },
            versionEsperada = (int?)null,
        };

        var respCrear = await editor.PostAsync("/api/admin/publicaciones", solicitud);
        Assert.Equal(HttpStatusCode.Created, respCrear.StatusCode);
        var ficha = await respCrear.LeerAsync();
        var publicacionId = ficha.GetProperty("id").GetGuid();

        ficha = await Ayudas.TransicionAsync(editor, ficha, "enviar-revision");
        Assert.Equal("in_review", ficha.GetProperty("estado").GetString());
        ficha = await Ayudas.TransicionAsync(editor, ficha, "aprobar");
        Assert.Equal("approved", ficha.GetProperty("estado").GetString());
        ficha = await Ayudas.TransicionAsync(editor, ficha, "publicar");
        Assert.Equal("published", ficha.GetProperty("estado").GetString());
        Assert.Equal(1, ficha.GetProperty("versionPublicada").GetInt32());

        var respBusqueda = await anonimo.GetAsync(
            $"/api/publico/publicaciones?q={Uri.EscapeDataString($"nomina real verificacion {marca}")}&moduloSlug=nominas");
        Assert.Equal(HttpStatusCode.OK, respBusqueda.StatusCode);
        var busqueda = await respBusqueda.LeerAsync();
        Assert.Equal(1, busqueda.GetProperty("total").GetInt32());
        var slugId = busqueda.GetProperty("items")[0].GetProperty("slugId").GetString();
        Assert.False(string.IsNullOrWhiteSpace(slugId));

        var respDetalle = await anonimo.GetAsync($"/api/publico/publicaciones/{slugId}");
        Assert.Equal(HttpStatusCode.OK, respDetalle.StatusCode);
        var detalle = await respDetalle.LeerAsync();
        Assert.Equal("publicada", detalle.GetProperty("estado").GetString());
        Assert.Equal(3, detalle.GetProperty("archivos").GetArrayLength());

        var coincidenciasSha = true;
        foreach (var (archivoId, bytesOriginales, shaEsperado) in adjuntos)
        {
            var respPub = await anonimo.GetAsync($"/api/publico/publicaciones/{publicacionId}/archivos/{archivoId}/descargar");
            coincidenciasSha &= await VerificarDescargaAsync(respPub, bytesOriginales, shaEsperado);

            var respAdm = await editor.GetAsync($"/api/admin/publicaciones/{publicacionId}/archivos/{archivoId}/descargar");
            coincidenciasSha &= await VerificarDescargaAsync(respAdm, bytesOriginales, shaEsperado);
        }

        Assert.True(coincidenciasSha, "Todos los adjuntos deben coincidir byte a byte por SHA-256.");

        var tokensSensibles = ExtraerTokensParaVerificarFugas(bytesCsv, bytesLey, bytesPdf);
        var exclusiones = new HashSet<string>(StringComparer.Ordinal)
        {
            bytesCsv.Length.ToString(),
            bytesLey.Length.ToString(),
            bytesPdf.Length.ToString(),
        };
        await VerificarAuditoriaSinFiltracionesAsync(tokensSensibles, exclusiones);

        salida.WriteLine(
            $"Flujo vertical completo OK: 3 adjuntos reales (CSV + Ley 5189 + PDF), SHA-256 identico en descarga publica y admin: {coincidenciasSha}, 0 filtraciones en auditoria_eventos.");
    }

    private string? ObtenerRutaZip()
    {
        var ruta = Environment.GetEnvironmentVariable(VariableZip);
        if (string.IsNullOrWhiteSpace(ruta) || !File.Exists(ruta))
        {
            salida.WriteLine($"Omitido por falta de {VariableZip}.");
            return null;
        }

        return ruta;
    }

    private static (List<ZipArchiveEntry> Csvs, List<ZipArchiveEntry> Ley5189, List<ZipArchiveEntry> Pdfs)
        SeleccionarYValidarEntradas(ZipArchive zip)
    {
        var archivos = zip.Entries
            .Where(e => !string.IsNullOrEmpty(e.Name) && !e.FullName.EndsWith('/'))
            .ToList();

        var csvs = archivos
            .Where(e => e.FullName.Contains("SICCA", StringComparison.OrdinalIgnoreCase)
                        && e.Name.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            .OrderBy(e => e.FullName, StringComparer.Ordinal)
            .ToList();

        var ley5189 = archivos
            .Where(e => e.FullName.Contains("ley-5189", StringComparison.OrdinalIgnoreCase)
                        && (e.Name.EndsWith(".xls", StringComparison.OrdinalIgnoreCase)
                            || e.Name.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase)))
            .OrderBy(e => e.FullName, StringComparer.Ordinal)
            .ToList();

        var pdfs = archivos
            .Where(e => e.FullName.StartsWith("archivos/", StringComparison.OrdinalIgnoreCase)
                        && e.Name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            .OrderBy(e => e.FullName, StringComparer.Ordinal)
            .ToList();

        Assert.True(csvs.Count >= 20, $"Se esperaban >= 20 CSV reales *SICCA*.csv; encontrados: {csvs.Count}.");
        Assert.True(ley5189.Count >= 1, $"Se esperaban >= 1 XLS/XLSX reales *ley-5189*; encontrados: {ley5189.Count}.");
        Assert.True(pdfs.Count >= 1, $"Se esperaban >= 1 PDF reales bajo archivos/; encontrados: {pdfs.Count}.");

        return (csvs, ley5189, pdfs);
    }

    private static byte[] LeerBytes(ZipArchiveEntry entrada)
    {
        using var flujo = entrada.Open();
        using var ms = new MemoryStream();
        flujo.CopyTo(ms);
        return ms.ToArray();
    }

    private static string FormatearError(JsonElement err)
    {
        var codigo = err.TryGetProperty("codigo", out var c) ? c.GetString() : null;
        var detail = err.TryGetProperty("detail", out var d) ? d.GetString() : null;
        var errors = err.TryGetProperty("errors", out var e) ? e.ToString() : null;
        return $"codigo={codigo ?? "null"}, detail={detail ?? "null"}, errors={errors ?? "null"}";
    }

    private static async Task<(JsonElement Dto, bool RequirioConfirmacion)> SubirCsvConConfirmacionAsync(
        ClienteApi cliente, byte[] bytes, string nombre, int indice)
    {
        var resp = await cliente.SubirAsync(bytes, nombre);
        var requirioConfirmacion = false;
        string? codigo = null;

        if (resp.StatusCode == HttpStatusCode.BadRequest)
        {
            var err = await resp.LeerAsync();
            codigo = err.TryGetProperty("codigo", out var prop) ? prop.GetString() : null;
            if (codigo == "codificacion_no_confirmada")
            {
                requirioConfirmacion = true;
                resp = await cliente.SubirAsync(bytes, nombre, campos: new Dictionary<string, string>
                {
                    ["codificacion"] = "windows-1252",
                    ["confirmarCodificacion"] = "true",
                });
                if (resp.StatusCode != HttpStatusCode.Created)
                {
                    var errReintento = await resp.LeerAsync();
                    codigo = errReintento.TryGetProperty("codigo", out var prop2) ? prop2.GetString() : null;
                }
            }
        }

        Assert.True(resp.StatusCode == HttpStatusCode.Created,
            $"Fallo carga de planilla CSV #{indice}: HTTP {(int)resp.StatusCode} (codigo={codigo ?? "sin_codigo"}).");
        return (await resp.LeerAsync(), requirioConfirmacion);
    }

    private static async Task<JsonElement> SubirDirectoAsync(ClienteApi cliente, byte[] bytes, string nombre, string etiqueta)
    {
        var resp = await cliente.SubirAsync(bytes, nombre);
        string? codigo = null;
        if (resp.StatusCode != HttpStatusCode.Created)
        {
            var err = await resp.LeerAsync();
            codigo = err.TryGetProperty("codigo", out var prop) ? prop.GetString() : null;
        }

        Assert.True(resp.StatusCode == HttpStatusCode.Created,
            $"Fallo carga de archivo {etiqueta}: HTTP {(int)resp.StatusCode} (codigo={codigo ?? "sin_codigo"}).");
        return await resp.LeerAsync();
    }

    private static void VerificarCabecerasDescarga(HttpResponseMessage resp)
    {
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.True(resp.Content.Headers.ContentDisposition is not null,
            "La descarga debe incluir Content-Disposition.");
        var cd = string.Join(";", resp.Content.Headers.GetValues("Content-Disposition"));
        Assert.StartsWith("attachment", cd, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("nosniff", resp.Headers.GetValues("X-Content-Type-Options").Single());
    }

    private static async Task<bool> VerificarDescargaAsync(
        HttpResponseMessage resp, byte[] bytesOriginales, string shaEsperado)
    {
        VerificarCabecerasDescarga(resp);
        var descargados = await resp.Content.ReadAsByteArrayAsync();
        var shaDescargado = Convert.ToHexStringLower(SHA256.HashData(descargados));
        Assert.Equal(shaEsperado, shaDescargado);
        Assert.True(bytesOriginales.AsSpan().SequenceEqual(descargados),
            "Los bytes descargados no coinciden byte a byte con el original del ZIP.");
        return shaEsperado == shaDescargado && bytesOriginales.AsSpan().SequenceEqual(descargados);
    }

    private static async Task<bool> VerificarDescargaDesdeEntradaAsync(
        HttpResponseMessage resp, ZipArchiveEntry entrada, string shaEsperado)
    {
        VerificarCabecerasDescarga(resp);
        await using var flujoDescarga = await resp.Content.ReadAsStreamAsync();
        using var hasher = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        await using var flujoZip = entrada.Open();

        var bufDescarga = new byte[65536];
        var bufZip = new byte[65536];
        while (true)
        {
            var leidosDescarga = await flujoDescarga.ReadAsync(bufDescarga);
            if (leidosDescarga == 0)
            {
                Assert.Equal(0, await flujoZip.ReadAsync(bufZip.AsMemory(0, 1)));
                break;
            }

            hasher.AppendData(bufDescarga, 0, leidosDescarga);
            await flujoZip.ReadExactlyAsync(bufZip.AsMemory(0, leidosDescarga));
            Assert.True(bufDescarga.AsSpan(0, leidosDescarga).SequenceEqual(bufZip.AsSpan(0, leidosDescarga)),
                $"Los bytes descargados de {entrada.FullName} no coinciden con el ZIP.");
        }

        var shaDescargado = Convert.ToHexStringLower(hasher.GetHashAndReset());
        Assert.Equal(shaEsperado, shaDescargado);
        return shaEsperado == shaDescargado;
    }

    private static HashSet<string> ExtraerTokensParaVerificarFugas(byte[] bytesCsv, byte[] bytesLey, byte[] bytesPdf)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var texto = Encoding.GetEncoding(1252).GetString(bytesCsv);
        var tokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "%PDF-",
            Convert.ToBase64String(bytesCsv.AsSpan(0, Math.Min(24, bytesCsv.Length))),
            Convert.ToBase64String(bytesLey.AsSpan(0, Math.Min(24, bytesLey.Length))),
            Convert.ToBase64String(bytesPdf.AsSpan(0, Math.Min(24, bytesPdf.Length))),
        };

        var lineas = texto.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        foreach (var linea in lineas.Skip(1).Take(50))
        {
            if (linea.Length >= 8)
            {
                tokens.Add(linea);
            }

            foreach (var celda in linea.Split([';', ',']))
            {
                var limpia = celda.Trim().Trim('"');
                if (limpia.Length >= 6)
                {
                    tokens.Add(limpia);
                }
            }
        }

        return tokens;
    }

    private async Task VerificarAuditoriaSinFiltracionesAsync(HashSet<string> tokensSensibles, HashSet<string> exclusiones)
    {
        var acciones = new HashSet<string>(StringComparer.Ordinal);
        var filtracionDetectada = false;

        await using var cn = new NpgsqlConnection(fabrica.CadenaConexion);
        await cn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT accion, COALESCE(detalle, '') FROM auditoria_eventos", cn);
        await using var lector = await cmd.ExecuteReaderAsync();
        while (await lector.ReadAsync())
        {
            acciones.Add(lector.GetString(0));
            var detalle = lector.GetString(1);
            if (detalle.Length == 0)
            {
                continue;
            }

            foreach (var token in tokensSensibles)
            {
                if (!exclusiones.Contains(token) && detalle.Contains(token, StringComparison.OrdinalIgnoreCase))
                {
                    filtracionDetectada = true;
                    break;
                }
            }
        }

        Assert.False(filtracionDetectada, "Se detecto contenido de los archivos reales en auditoria_eventos.");
        Assert.Contains("archivos.subido", acciones);
        Assert.Contains("publicaciones.creada", acciones);
        Assert.Contains("publicaciones.enviada", acciones);
        Assert.Contains("publicaciones.aprobada", acciones);
        Assert.Contains("publicaciones.publicada", acciones);
        Assert.Contains("archivos.descarga_admin", acciones);
    }
}
