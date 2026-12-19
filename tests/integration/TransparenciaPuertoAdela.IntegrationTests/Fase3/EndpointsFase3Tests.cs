using System.Net;
using System.Security.Cryptography;
using TransparenciaPuertoAdela.Contracts.Seguridad;

namespace TransparenciaPuertoAdela.IntegrationTests.Fase3;

public class EndpointsFase3Tests(PortalFactory fabrica) : IClassFixture<PortalFactory>
{
    private static readonly Guid IdCualquiera = Guid.NewGuid();

    // ---------- 401 / 403 / MFA / CSRF ----------

    [Theory]
    [InlineData("GET", "/api/admin/modulos")]
    [InlineData("POST", "/api/admin/modulos")]
    [InlineData("PUT", "/api/admin/modulos/00000000-0000-0000-0000-000000000001")]
    [InlineData("POST", "/api/admin/modulos/00000000-0000-0000-0000-000000000001/archivar")]
    [InlineData("POST", "/api/admin/archivos")]
    [InlineData("GET", "/api/admin/archivos/00000000-0000-0000-0000-000000000001/vista-previa")]
    [InlineData("GET", "/api/admin/publicaciones")]
    [InlineData("GET", "/api/admin/publicaciones/00000000-0000-0000-0000-000000000001")]
    [InlineData("POST", "/api/admin/publicaciones")]
    [InlineData("PUT", "/api/admin/publicaciones/00000000-0000-0000-0000-000000000001")]
    [InlineData("POST", "/api/admin/publicaciones/00000000-0000-0000-0000-000000000001/nueva-version")]
    [InlineData("POST", "/api/admin/publicaciones/00000000-0000-0000-0000-000000000001/enviar-revision")]
    [InlineData("POST", "/api/admin/publicaciones/00000000-0000-0000-0000-000000000001/aprobar")]
    [InlineData("POST", "/api/admin/publicaciones/00000000-0000-0000-0000-000000000001/rechazar")]
    [InlineData("POST", "/api/admin/publicaciones/00000000-0000-0000-0000-000000000001/publicar")]
    [InlineData("POST", "/api/admin/publicaciones/00000000-0000-0000-0000-000000000001/archivar")]
    [InlineData("GET", "/api/admin/publicaciones/00000000-0000-0000-0000-000000000001/archivos/00000000-0000-0000-0000-000000000002/descargar")]
    public async Task Anonimo_recibe_401_en_cada_endpoint_admin(string metodo, string url)
    {
        using var c = new ClienteApi(fabrica);
        var r = metodo switch
        {
            "GET" => await c.GetAsync(url),
            "PUT" => await c.PutAsync(url, new { }),
            _ => await c.PostAsync(url, new { }),
        };
        Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
    }

    [Fact]
    public async Task Auditor_solo_lee_y_recibe_403_en_toda_escritura_y_transicion()
    {
        using var editor = await Ayudas.EditorAsync(fabrica);
        var publicada = await Ayudas.PublicadaAsync(editor, "Ficha para auditor");
        using var auditor = await Ayudas.EditorAsync(fabrica, Roles.AuditorUta);

        Assert.Equal(HttpStatusCode.OK, (await auditor.GetAsync("/api/admin/modulos")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await auditor.GetAsync("/api/admin/publicaciones")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await auditor.GetAsync($"/api/admin/publicaciones/{publicada.GetProperty("id").GetGuid()}")).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await auditor.PostAsync("/api/admin/modulos", new { nombre = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await auditor.SubirAsync(Ayudas.CsvNomina(), "n.csv")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await auditor.PostAsync("/api/admin/publicaciones", new { titulo = "x" })).StatusCode);
        var id = publicada.GetProperty("id").GetGuid();
        foreach (var accion in new[] { "nueva-version", "enviar-revision", "aprobar", "rechazar", "publicar", "archivar" })
        {
            Assert.Equal(HttpStatusCode.Forbidden,
                (await auditor.PostAsync($"/api/admin/publicaciones/{id}/{accion}", new { versionEsperada = 1 })).StatusCode);
        }
    }

    [Fact]
    public async Task Rol_sin_modules_write_recibe_403_al_crear_modulos()
    {
        // Responsable de area tiene modules.read pero no modules.write.
        using var c = await Ayudas.EditorAsync(fabrica, Roles.ResponsableArea);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/admin/modulos")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsync("/api/admin/modulos", new { nombre = "x" })).StatusCode);
    }

    [Fact]
    public async Task Admin_sin_mfa_recibe_403_en_todo()
    {
        var (email, _) = await SembradoPrueba.CrearUsuarioAsync(fabrica, Roles.AdministradorInstitucional);
        using var c = new ClienteApi(fabrica);
        Assert.Equal(HttpStatusCode.OK, (await c.LoginAsync(email, PortalFactory.PasswordUsuarios)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/admin/modulos")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/admin/publicaciones")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.SubirAsync(Ayudas.CsvNomina(), "n.csv")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsync("/api/admin/publicaciones", new { titulo = "x" })).StatusCode);
    }

    [Fact]
    public async Task Toda_mutacion_sin_csrf_es_400_incluida_la_carga_multipart()
    {
        using var c = await Ayudas.EditorAsync(fabrica);
        var m = await Ayudas.ModuloAsync(c);
        var a = await Ayudas.SubirOkAsync(c);
        var f = await Ayudas.CrearFichaAsync(c, "Sin csrf", m.GetProperty("id").GetGuid(), a.GetProperty("id").GetGuid());
        var id = f.GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsync("/api/admin/modulos", new { nombre = "x" }, conCsrf: false)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsync($"/api/admin/modulos/{m.GetProperty("id").GetGuid()}", new { }, conCsrf: false)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.SubirAsync(Ayudas.CsvNomina(), "n.csv", conCsrf: false)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsync("/api/admin/publicaciones", new { titulo = "x" }, conCsrf: false)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsync($"/api/admin/publicaciones/{id}", new { }, conCsrf: false)).StatusCode);
        foreach (var accion in new[] { "nueva-version", "enviar-revision", "aprobar", "rechazar", "publicar", "archivar" })
        {
            Assert.Equal(HttpStatusCode.BadRequest,
                (await c.PostAsync($"/api/admin/publicaciones/{id}/{accion}", new { versionEsperada = 1 }, conCsrf: false)).StatusCode);
        }

        // Nada cambio.
        Assert.Equal("draft", (await (await c.GetAsync($"/api/admin/publicaciones/{id}")).LeerAsync()).GetProperty("estado").GetString());
    }

    // ---------- Flujo completo, un solo usuario ----------

    [Fact]
    public async Task Un_solo_usuario_completa_el_flujo_y_los_bytes_publicos_son_los_subidos_con_cedula_y_correo()
    {
        using var c = await Ayudas.EditorAsync(fabrica);
        using var anonimo = new ClienteApi(fabrica);
        var original = Ayudas.CsvNomina("flujo");
        var m = await Ayudas.ModuloAsync(c);
        var a = await Ayudas.SubirOkAsync(c, original);
        Assert.Equal("no_escaneado", a.GetProperty("scanStatus").GetString());
        Assert.Equal("csv", a.GetProperty("tipoValidado").GetString());
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(original)), a.GetProperty("sha256").GetString());

        var f = await Ayudas.CrearFichaAsync(c, "Nómina flujo completo", m.GetProperty("id").GetGuid(), a.GetProperty("id").GetGuid());
        var id = f.GetProperty("id").GetGuid();
        var archivoId = a.GetProperty("id").GetGuid();

        // Antes de publicar: el publico no ve nada (404).
        Assert.Equal(HttpStatusCode.NotFound, (await anonimo.GetAsync($"/api/publico/publicaciones/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await anonimo.GetAsync($"/api/publico/publicaciones/{id}/archivos/{archivoId}/descargar")).StatusCode);

        f = await Ayudas.TransicionAsync(c, f, "enviar-revision");
        Assert.Equal("in_review", f.GetProperty("estado").GetString());
        f = await Ayudas.TransicionAsync(c, f, "aprobar");
        f = await Ayudas.TransicionAsync(c, f, "publicar");
        Assert.Equal("published", f.GetProperty("estado").GetString());
        Assert.Equal(1, f.GetProperty("versionPublicada").GetInt32());

        // Busqueda publica sin acentos.
        var busqueda = await (await anonimo.GetAsync("/api/publico/publicaciones?q=NOMINA%20flujo")).LeerAsync();
        Assert.Equal(1, busqueda.GetProperty("total").GetInt32());
        var slugId = busqueda.GetProperty("items")[0].GetProperty("slugId").GetString();

        var detalle = await anonimo.GetAsync($"/api/publico/publicaciones/{slugId}");
        Assert.Equal(HttpStatusCode.OK, detalle.StatusCode);
        var texto = await detalle.Content.ReadAsStringAsync();
        Assert.DoesNotContain("@test.local", texto); // sin actores
        Assert.DoesNotContain("creadoPor", texto);

        // Descarga publica: bytes identicos, attachment y nosniff.
        var descarga = await anonimo.GetAsync($"/api/publico/publicaciones/{id}/archivos/{archivoId}/descargar");
        Assert.Equal(HttpStatusCode.OK, descarga.StatusCode);
        Assert.Equal(original, await descarga.Content.ReadAsByteArrayAsync());
        Assert.StartsWith("attachment", descarga.Content.Headers.ContentDisposition!.ToString());
        Assert.Equal("nosniff", descarga.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Contains("1.111.111", System.Text.Encoding.UTF8.GetString(original)); // la cedula viaja intacta

        // Descarga admin: mismos bytes.
        var admin = await c.GetAsync($"/api/admin/publicaciones/{id}/archivos/{archivoId}/descargar");
        Assert.Equal(original, await admin.Content.ReadAsByteArrayAsync());

        // Vista previa: advertencia de formulas ausente (negativo simple no cuenta) y sin alterar.
        var vp = await (await c.GetAsync($"/api/admin/archivos/{archivoId}/vista-previa")).LeerAsync();
        Assert.Equal("1.111.111", vp.GetProperty("filas")[0][1].GetString());
        Assert.False(vp.GetProperty("advertenciaFormulas").GetBoolean());

        // Corregir lo publicado: nueva version + edicion no cambian lo publico.
        f = await Ayudas.TransicionAsync(c, f, "nueva-version");
        Assert.Equal("draft", f.GetProperty("estado").GetString());
        var editar = await c.PutAsync($"/api/admin/publicaciones/{id}",
            Ayudas.Ficha("Titulo CORREGIDO privado", m.GetProperty("id").GetGuid(), archivoId, f.GetProperty("tokenConcurrencia").GetInt32()));
        Assert.Equal(HttpStatusCode.OK, editar.StatusCode);
        var publico = await (await anonimo.GetAsync($"/api/publico/publicaciones/{id}")).LeerAsync();
        Assert.Equal("Nómina flujo completo", publico.GetProperty("titulo").GetString());
        Assert.Equal(1, publico.GetProperty("version").GetInt32());

        // Retirar (archivar, sin motivo): retirada, sin archivos ni descarga.
        f = await editar.LeerAsync();
        var archivar = await c.PostAsync($"/api/admin/publicaciones/{id}/archivar", new { versionEsperada = f.GetProperty("tokenConcurrencia").GetInt32() });
        Assert.Equal(HttpStatusCode.OK, archivar.StatusCode);
        var retirada = await (await anonimo.GetAsync($"/api/publico/publicaciones/{id}")).LeerAsync();
        Assert.Equal("retirada", retirada.GetProperty("estado").GetString());
        Assert.Empty(retirada.GetProperty("archivos").EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound,
            (await anonimo.GetAsync($"/api/publico/publicaciones/{id}/archivos/{archivoId}/descargar")).StatusCode);
        Assert.Equal(0, (await (await anonimo.GetAsync("/api/publico/publicaciones?q=flujo%20completo")).LeerAsync()).GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task Rechazar_sin_motivo_y_el_historial_registra_todo()
    {
        using var c = await Ayudas.EditorAsync(fabrica);
        var m = await Ayudas.ModuloAsync(c);
        var a = await Ayudas.SubirOkAsync(c);
        var f = await Ayudas.CrearFichaAsync(c, "Para rechazar", m.GetProperty("id").GetGuid(), a.GetProperty("id").GetGuid());
        f = await Ayudas.TransicionAsync(c, f, "enviar-revision");
        f = await Ayudas.TransicionAsync(c, f, "rechazar");
        Assert.Equal("rejected", f.GetProperty("estado").GetString());
        var eventos = f.GetProperty("revisiones").EnumerateArray().Select(x => x.GetProperty("evento").GetString()).ToArray();
        Assert.Equal(["creada", "enviada", "rechazada"], eventos);
    }

    // ---------- 409 ----------

    [Fact]
    public async Task Conflictos_409_version_vieja_transicion_invalida_y_trabajo_abierto()
    {
        using var c = await Ayudas.EditorAsync(fabrica);
        var m = await Ayudas.ModuloAsync(c);
        var a = await Ayudas.SubirOkAsync(c);
        var mid = m.GetProperty("id").GetGuid();
        var aid = a.GetProperty("id").GetGuid();
        var f = await Ayudas.CrearFichaAsync(c, "Conflictos", mid, aid);
        var id = f.GetProperty("id").GetGuid();
        var token = f.GetProperty("tokenConcurrencia").GetInt32();

        // Transicion invalida: aprobar un borrador; publicar un borrador; nueva-version con trabajo abierto.
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsync($"/api/admin/publicaciones/{id}/aprobar", new { versionEsperada = token })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsync($"/api/admin/publicaciones/{id}/publicar", new { versionEsperada = token })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsync($"/api/admin/publicaciones/{id}/nueva-version", new { versionEsperada = token })).StatusCode);

        // Version esperada vieja.
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsync($"/api/admin/publicaciones/{id}/enviar-revision", new { versionEsperada = token + 7 })).StatusCode);
        var rr = await c.PutAsync($"/api/admin/publicaciones/{id}", Ayudas.Ficha("Otro", mid, aid, token + 7));
        Assert.True(rr.StatusCode == HttpStatusCode.Conflict, await rr.Content.ReadAsStringAsync());

        // PUT correcto, y luego el token anterior ya es viejo.
        Assert.Equal(HttpStatusCode.OK, (await c.PutAsync($"/api/admin/publicaciones/{id}", Ayudas.Ficha("Otro titulo", mid, aid, token))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await c.PutAsync($"/api/admin/publicaciones/{id}", Ayudas.Ficha("Tercero", mid, aid, token))).StatusCode);

        // Aprobada no se edita ni vuelve a borrador.
        var actual = await (await c.GetAsync($"/api/admin/publicaciones/{id}")).LeerAsync();
        actual = await Ayudas.TransicionAsync(c, actual, "enviar-revision");
        actual = await Ayudas.TransicionAsync(c, actual, "aprobar");
        var edicion = await c.PutAsync($"/api/admin/publicaciones/{id}", Ayudas.Ficha("No debe", mid, aid, actual.GetProperty("tokenConcurrencia").GetInt32()));
        Assert.Equal(HttpStatusCode.Conflict, edicion.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsync($"/api/admin/publicaciones/{id}/nueva-version",
            new { versionEsperada = actual.GetProperty("tokenConcurrencia").GetInt32() })).StatusCode);

        // Archivada es terminal.
        actual = await Ayudas.TransicionAsync(c, actual, "archivar");
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsync($"/api/admin/publicaciones/{id}/publicar",
            new { versionEsperada = actual.GetProperty("tokenConcurrencia").GetInt32() })).StatusCode);
    }

    [Fact]
    public async Task Dos_publicar_simultaneos_uno_gana_y_el_otro_recibe_409()
    {
        using var c1 = await Ayudas.EditorAsync(fabrica);
        using var c2 = await Ayudas.EditorAsync(fabrica);
        var m = await Ayudas.ModuloAsync(c1);
        var a = await Ayudas.SubirOkAsync(c1);
        var f = await Ayudas.CrearFichaAsync(c1, "Carrera de publicar", m.GetProperty("id").GetGuid(), a.GetProperty("id").GetGuid());
        f = await Ayudas.TransicionAsync(c1, f, "enviar-revision");
        f = await Ayudas.TransicionAsync(c1, f, "aprobar");
        var id = f.GetProperty("id").GetGuid();
        var token = f.GetProperty("tokenConcurrencia").GetInt32();

        var r1 = await c1.PostAsync($"/api/admin/publicaciones/{id}/publicar", new { versionEsperada = token });
        var r2 = await c2.PostAsync($"/api/admin/publicaciones/{id}/publicar", new { versionEsperada = token });
        Assert.Equal(HttpStatusCode.OK, r1.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, r2.StatusCode);
    }

    [Fact]
    public async Task Modulos_slug_repetido_ciclo_y_token_viejo_dan_409_y_el_padre_inexistente_400()
    {
        using var c = await Ayudas.EditorAsync(fabrica);
        var sufijo = Guid.NewGuid().ToString("N")[..6];
        var raiz = await Ayudas.ModuloAsync(c, "Raiz " + sufijo);
        var hijoResp = await c.PostAsync("/api/admin/modulos", new { parentId = raiz.GetProperty("id").GetGuid(), nombre = "Hijo " + sufijo, orden = 2 });
        Assert.Equal(HttpStatusCode.Created, hijoResp.StatusCode);
        var hijo = await hijoResp.LeerAsync();

        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsync("/api/admin/modulos", new { slug = raiz.GetProperty("slug").GetString(), nombre = "Dup" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsync("/api/admin/modulos", new { parentId = Guid.NewGuid(), nombre = "Huerfano" })).StatusCode);

        // Ciclo: la raiz pasa a ser hija de su propio hijo.
        var ciclo = await c.PutAsync($"/api/admin/modulos/{raiz.GetProperty("id").GetGuid()}", new
        {
            parentId = hijo.GetProperty("id").GetGuid(), slug = raiz.GetProperty("slug").GetString(), nombre = "Raiz " + sufijo,
            orden = 1, visible = true, versionEsperada = raiz.GetProperty("tokenConcurrencia").GetInt32(),
        });
        Assert.Equal(HttpStatusCode.Conflict, ciclo.StatusCode);

        // Token viejo.
        var viejo = await c.PutAsync($"/api/admin/modulos/{raiz.GetProperty("id").GetGuid()}", new
        {
            parentId = (Guid?)null, slug = raiz.GetProperty("slug").GetString(), nombre = "Renombrado",
            orden = 1, visible = true, versionEsperada = 999,
        });
        Assert.Equal(HttpStatusCode.Conflict, viejo.StatusCode);

        // Editar bien y archivar con el token nuevo; luego el token anterior queda viejo.
        var ok = await c.PutAsync($"/api/admin/modulos/{raiz.GetProperty("id").GetGuid()}", new
        {
            parentId = (Guid?)null, slug = raiz.GetProperty("slug").GetString(), nombre = "Renombrado " + sufijo,
            orden = 1, visible = true, versionEsperada = raiz.GetProperty("tokenConcurrencia").GetInt32(),
        });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var editado = await ok.LeerAsync();
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsync($"/api/admin/modulos/{raiz.GetProperty("id").GetGuid()}/archivar",
            new { versionEsperada = raiz.GetProperty("tokenConcurrencia").GetInt32() })).StatusCode);
        var archivado = await c.PostAsync($"/api/admin/modulos/{raiz.GetProperty("id").GetGuid()}/archivar",
            new { versionEsperada = editado.GetProperty("tokenConcurrencia").GetInt32() });
        Assert.Equal(HttpStatusCode.OK, archivado.StatusCode);
        Assert.False((await archivado.LeerAsync()).GetProperty("activo").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, (await c.PutAsync($"/api/admin/modulos/{Guid.NewGuid()}", new
        {
            parentId = (Guid?)null, slug = "x", nombre = "x", orden = 1, visible = true, versionEsperada = 1,
        })).StatusCode);
    }

    // ---------- IDOR / responsable de area ----------

    [Fact]
    public async Task Responsable_de_area_solo_ve_y_opera_lo_propio_y_lo_ajeno_es_404()
    {
        using var ana = await Ayudas.EditorAsync(fabrica, Roles.ResponsableArea);
        using var beto = await Ayudas.EditorAsync(fabrica, Roles.ResponsableArea);
        using var global = await Ayudas.EditorAsync(fabrica);

        var m = await Ayudas.ModuloAsync(global);
        var mid = m.GetProperty("id").GetGuid();
        var aA = await Ayudas.SubirOkAsync(ana);
        var aB = await Ayudas.SubirOkAsync(beto);
        var fA = await Ayudas.CrearFichaAsync(ana, "Ficha de Ana IDOR", mid, aA.GetProperty("id").GetGuid());
        var fB = await Ayudas.CrearFichaAsync(beto, "Ficha de Beto IDOR", mid, aB.GetProperty("id").GetGuid());
        var idA = fA.GetProperty("id").GetGuid();
        var idB = fB.GetProperty("id").GetGuid();
        var archA = aA.GetProperty("id").GetGuid();
        var archB = aB.GetProperty("id").GetGuid();

        // Lectura y listado.
        Assert.Equal(HttpStatusCode.OK, (await ana.GetAsync($"/api/admin/publicaciones/{idA}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ana.GetAsync($"/api/admin/publicaciones/{idB}")).StatusCode);
        var lista = await (await ana.GetAsync("/api/admin/publicaciones?tamano=100")).LeerAsync();
        Assert.All(lista.GetProperty("items").EnumerateArray(), i => Assert.NotEqual(idB, i.GetProperty("id").GetGuid()));
        Assert.Contains(lista.GetProperty("items").EnumerateArray(), i => i.GetProperty("id").GetGuid() == idA);

        // Edicion y transiciones ajenas: 404.
        Assert.Equal(HttpStatusCode.NotFound, (await ana.PutAsync($"/api/admin/publicaciones/{idB}",
            Ayudas.Ficha("Hack", mid, archA, fB.GetProperty("tokenConcurrencia").GetInt32()))).StatusCode);
        foreach (var accion in new[] { "enviar-revision", "aprobar", "publicar", "archivar", "nueva-version", "rechazar" })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await ana.PostAsync($"/api/admin/publicaciones/{idB}/{accion}",
                new { versionEsperada = fB.GetProperty("tokenConcurrencia").GetInt32() })).StatusCode);
        }

        // Descarga y vista previa ajenas: 404. Descarga de archivo propio por la ficha ajena: 404.
        Assert.Equal(HttpStatusCode.NotFound, (await ana.GetAsync($"/api/admin/publicaciones/{idB}/archivos/{archB}/descargar")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ana.GetAsync($"/api/admin/archivos/{archB}/vista-previa")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await ana.GetAsync($"/api/admin/archivos/{archA}/vista-previa")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ana.GetAsync($"/api/admin/publicaciones/{idA}/archivos/{archB}/descargar")).StatusCode);

        // Adjuntar un archivo ajeno: rechazado igual que uno inexistente (no revela existencia).
        var ajeno = await ana.PostAsync("/api/admin/publicaciones", Ayudas.Ficha("Con archivo ajeno", mid, archB));
        var inexistente = await ana.PostAsync("/api/admin/publicaciones", Ayudas.Ficha("Con archivo inexistente", mid, Guid.NewGuid()));
        Assert.Equal(HttpStatusCode.BadRequest, ajeno.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, inexistente.StatusCode);
        Assert.Equal((await ajeno.LeerAsync()).GetProperty("errors").ToString(), (await inexistente.LeerAsync()).GetProperty("errors").ToString());

        // El rol global ve todo y el responsable puede completar el flujo de lo suyo (D2/D3).
        Assert.Equal(HttpStatusCode.OK, (await global.GetAsync($"/api/admin/publicaciones/{idB}")).StatusCode);
        var f = await Ayudas.TransicionAsync(ana, fA, "enviar-revision");
        f = await Ayudas.TransicionAsync(ana, f, "aprobar");
        f = await Ayudas.TransicionAsync(ana, f, "publicar");
        Assert.Equal("published", f.GetProperty("estado").GetString());
    }

    [Fact]
    public async Task Descarga_admin_registra_auditoria_sin_contenido()
    {
        using var c = await Ayudas.EditorAsync(fabrica);
        var m = await Ayudas.ModuloAsync(c);
        var a = await Ayudas.SubirOkAsync(c);
        var f = await Ayudas.CrearFichaAsync(c, "Auditoria descarga", m.GetProperty("id").GetGuid(), a.GetProperty("id").GetGuid());
        var id = f.GetProperty("id").GetGuid();
        var aid = a.GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync($"/api/admin/publicaciones/{id}/archivos/{aid}/descargar")).StatusCode);

        var detalle = (string)(await BaseDatosPrueba.EscalarAsync(fabrica.CadenaConexion,
            $"SELECT detalle FROM auditoria_eventos WHERE accion = 'archivos.descarga_admin' AND entidad_id = '{aid}' LIMIT 1"))!;
        Assert.Equal($"publicacion={id}", detalle);

        // Ninguna auditoria contiene datos de la nomina (cedulas, correos) ni contenido.
        var sospechosas = await BaseDatosPrueba.EscalarAsync(fabrica.CadenaConexion,
            "SELECT count(*) FROM auditoria_eventos WHERE detalle ILIKE '%1.111.111%' OR detalle ILIKE '%ejemplo.invalid%' OR detalle ILIKE '%CEDULA%'");
        Assert.Equal(0L, sospechosas);
    }

    // ---------- Archivos: validacion y limites ----------

    [Fact]
    public async Task Carga_acepta_mas_de_25MB_por_defecto_y_corte_exacto_da_413_sin_dejar_restos()
    {
        Assert.Equal(200L * 1024 * 1024, new TransparenciaPuertoAdela.Api.Almacenamiento.OpcionesAlmacenamiento().TamanoMaximoBytes);

        // El tope por defecto (200 MB) acepta archivos mayores a 25 MB.
        using var cDefecto = await Ayudas.EditorAsync(fabrica);
        var mayorA25Mb = 26 * 1024 * 1024;
        var okDefecto = await cDefecto.SubirAsync(CsvDeTamano(mayorA25Mb), "mayor-25mb.csv");
        Assert.Equal(HttpStatusCode.Created, okDefecto.StatusCode);
        Assert.Equal(mayorA25Mb, (await okDefecto.LeerAsync()).GetProperty("tamanoBytes").GetInt64());
        Assert.Empty(Directory.GetFiles(Path.Combine(fabrica.RutaArchivos, "tmp")));

        // Corte exacto configurable: tope pasa (201) y tope + 1 da 413 con codigo estable y sin restos en tmp/.
        BaseDatosPrueba.Crear(out var nombre);
        try
        {
            const int tope = 2 * 1024 * 1024;
            using var limitada = PortalFactory.Con(nombre, 1000, tamanoMaximoArchivo: tope);
            using var c = await Ayudas.EditorAsync(limitada);

            var exacto = CsvDeTamano(tope);
            var ok = await c.SubirAsync(exacto, "exacto.csv");
            Assert.Equal(HttpStatusCode.Created, ok.StatusCode);
            Assert.Equal(tope, (await ok.LeerAsync()).GetProperty("tamanoBytes").GetInt64());

            var exceso = await c.SubirAsync(CsvDeTamano(tope + 1), "exceso.csv");
            Assert.Equal(HttpStatusCode.RequestEntityTooLarge, exceso.StatusCode);
            Assert.Equal("archivo_demasiado_grande", (await exceso.LeerAsync()).GetProperty("codigo").GetString());

            var enorme = await c.SubirAsync(new byte[tope + 3 * 1024 * 1024], "enorme.csv");
            Assert.Equal(HttpStatusCode.RequestEntityTooLarge, enorme.StatusCode);

            var tmp = Path.Combine(limitada.RutaArchivos, "tmp");
            Assert.Empty(Directory.GetFiles(tmp));
        }
        finally
        {
            BaseDatosPrueba.Eliminar(nombre);
        }
    }

    [Fact]
    public async Task Carga_invalida_es_400_y_no_se_guarda_nada()
    {
        using var c = await Ayudas.EditorAsync(fabrica);
        var antes = Directory.GetFiles(fabrica.RutaArchivos, "*", SearchOption.AllDirectories).Length;

        Assert.Equal(HttpStatusCode.BadRequest, (await c.SubirAsync([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1], "falso.pdf")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.SubirAsync("MZ"u8.ToArray(), "programa.exe")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.SubirAsync([], "vacio.csv")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.SubirAsync("a;b\n1;2;3\n"u8.ToArray(), "malo.csv")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.SubirAsync("a;b\n1;\02\n"u8.ToArray(), "nul.csv")).StatusCode);

        Assert.Equal(antes, Directory.GetFiles(fabrica.RutaArchivos, "*", SearchOption.AllDirectories).Length);
    }

    [Fact]
    public async Task Windows1252_requiere_confirmacion_y_se_guarda_sin_alterar_los_bytes()
    {
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
        var bytes = System.Text.Encoding.GetEncoding(1252).GetBytes("NOMBRE;CEDULA\nJosé Núñez;3.333.333\n");
        using var c = await Ayudas.EditorAsync(fabrica);

        Assert.Equal(HttpStatusCode.BadRequest, (await c.SubirAsync(bytes, "w.csv")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await c.SubirAsync(bytes, "w.csv", campos: new Dictionary<string, string> { ["codificacion"] = "windows-1252" })).StatusCode);
        var r = await c.SubirAsync(bytes, "w.csv", campos: new Dictionary<string, string>
        {
            ["codificacion"] = "windows-1252", ["confirmarCodificacion"] = "true",
        });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        var dto = await r.LeerAsync();
        Assert.Equal("windows-1252", dto.GetProperty("codificacion").GetString());

        var vp = await (await c.GetAsync($"/api/admin/archivos/{dto.GetProperty("id").GetGuid()}/vista-previa")).LeerAsync();
        Assert.Equal("José Núñez", vp.GetProperty("filas")[0][0].GetString());
    }

    [Fact]
    public async Task Vista_previa_advierte_formulas_sin_neutralizarlas_y_solo_existe_para_csv()
    {
        using var c = await Ayudas.EditorAsync(fabrica);
        var csv = System.Text.Encoding.UTF8.GetBytes("NOMBRE;CEDULA\nAna;=HYPERLINK(\"x\")\nBeto;@cmd\n");
        var a = await Ayudas.SubirOkAsync(c, csv);
        var vp = await (await c.GetAsync($"/api/admin/archivos/{a.GetProperty("id").GetGuid()}/vista-previa")).LeerAsync();
        Assert.True(vp.GetProperty("advertenciaFormulas").GetBoolean());
        Assert.Equal(2, vp.GetProperty("celdasConFormula").GetInt32());
        Assert.Equal("=HYPERLINK(\"x\")", vp.GetProperty("filas")[0][1].GetString());

        var pdf = await c.SubirAsync("%PDF-1.4 prueba"u8.ToArray(), "doc.pdf");
        Assert.Equal(HttpStatusCode.Created, pdf.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await c.GetAsync($"/api/admin/archivos/{(await pdf.LeerAsync()).GetProperty("id").GetGuid()}/vista-previa")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/admin/archivos/{IdCualquiera}/vista-previa")).StatusCode);
    }

    [Fact]
    public async Task Mismo_contenido_dos_cargas_dos_filas_con_dueno_y_una_sola_copia_en_disco()
    {
        using var ana = await Ayudas.EditorAsync(fabrica);
        using var beto = await Ayudas.EditorAsync(fabrica);
        var bytes = Ayudas.CsvNomina("dedup-" + Guid.NewGuid().ToString("N"));
        var a1 = await Ayudas.SubirOkAsync(ana, bytes);
        var a2 = await Ayudas.SubirOkAsync(beto, bytes);
        Assert.NotEqual(a1.GetProperty("id").GetGuid(), a2.GetProperty("id").GetGuid());
        var sha = a1.GetProperty("sha256").GetString();
        Assert.Equal(2L, await BaseDatosPrueba.EscalarAsync(fabrica.CadenaConexion, $"SELECT count(*) FROM archivos WHERE sha256 = '{sha}'"));
        Assert.Equal(1L, await BaseDatosPrueba.EscalarAsync(fabrica.CadenaConexion, $"SELECT count(DISTINCT storage_key) FROM archivos WHERE sha256 = '{sha}'"));
        Assert.Equal(2L, await BaseDatosPrueba.EscalarAsync(fabrica.CadenaConexion, $"SELECT count(DISTINCT creado_por) FROM archivos WHERE sha256 = '{sha}'"));
    }

    // ---------- Publico ----------

    [Fact]
    public async Task Existe_el_unico_modulo_nominas_sembrado_y_es_publico()
    {
        using var anonimo = new ClienteApi(fabrica);
        var lista = await (await anonimo.GetAsync("/api/publico/modulos")).LeerAsync();
        Assert.Single(lista.EnumerateArray(), m => m.GetProperty("slug").GetString() == "nominas");
        Assert.Equal(HttpStatusCode.OK, (await anonimo.GetAsync("/api/publico/modulos/nominas")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await anonimo.GetAsync("/api/publico/modulos/no-existe")).StatusCode);
        Assert.Equal(1L, await BaseDatosPrueba.EscalarAsync(fabrica.CadenaConexion, "SELECT count(*) FROM modulos WHERE slug = 'nominas'"));
    }

    [Fact]
    public async Task La_siembra_de_modulos_es_idempotente_con_varias_instancias_sobre_la_misma_bd()
    {
        BaseDatosPrueba.Crear(out var nombre);
        try
        {
            using var f1 = PortalFactory.Con(nombre, 1000);
            using var f2 = PortalFactory.Con(nombre, 1000);
            await Task.WhenAll(Task.Run(() => f1.CreateClient()), Task.Run(() => f2.CreateClient()));
            // 3 grupos de la migracion GruposDeModulos + "nominas" sembrado una sola vez (no duplicado por las dos instancias).
            Assert.Equal(4L, await BaseDatosPrueba.EscalarAsync(f1.CadenaConexion, "SELECT count(*) FROM modulos"));
            Assert.Equal(1L, await BaseDatosPrueba.EscalarAsync(f1.CadenaConexion, "SELECT count(*) FROM modulos WHERE slug = 'nominas'"));
        }
        finally
        {
            BaseDatosPrueba.Eliminar(nombre);
        }
    }

    [Fact]
    public async Task Publico_nunca_expone_borradores_ni_archivos_no_publicados_por_id_directo()
    {
        using var c = await Ayudas.EditorAsync(fabrica);
        using var anonimo = new ClienteApi(fabrica);
        var m = await Ayudas.ModuloAsync(c);
        var a = await Ayudas.SubirOkAsync(c);
        var f = await Ayudas.CrearFichaAsync(c, "Borrador secreto", m.GetProperty("id").GetGuid(), a.GetProperty("id").GetGuid());
        var id = f.GetProperty("id").GetGuid();
        var aid = a.GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.NotFound, (await anonimo.GetAsync($"/api/publico/publicaciones/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await anonimo.GetAsync($"/api/publico/publicaciones/{f.GetProperty("slugId").GetString()}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await anonimo.GetAsync($"/api/publico/publicaciones/{id}/archivos/{aid}/descargar")).StatusCode);
        Assert.Equal(0, (await (await anonimo.GetAsync("/api/publico/publicaciones?q=borrador%20secreto")).LeerAsync()).GetProperty("total").GetInt32());

        // Publicada la ficha, un archivo privado ajeno a ella sigue dando 404 por esa misma ficha.
        var otro = await Ayudas.SubirOkAsync(c);
        f = await Ayudas.TransicionAsync(c, f, "enviar-revision");
        f = await Ayudas.TransicionAsync(c, f, "aprobar");
        await Ayudas.TransicionAsync(c, f, "publicar");
        Assert.Equal(HttpStatusCode.OK, (await anonimo.GetAsync($"/api/publico/publicaciones/{id}/archivos/{aid}/descargar")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await anonimo.GetAsync($"/api/publico/publicaciones/{id}/archivos/{otro.GetProperty("id").GetGuid()}/descargar")).StatusCode);
    }

    [Fact]
    public async Task Content_disposition_es_siempre_attachment_con_nombre_saneado()
    {
        using var c = await Ayudas.EditorAsync(fabrica);
        using var anonimo = new ClienteApi(fabrica);
        var m = await Ayudas.ModuloAsync(c);
        var a = await Ayudas.SubirOkAsync(c, Ayudas.CsvNomina("nombre-raro"), "..\\..\\evil;x/nómina.csv");
        Assert.DoesNotContain("..", a.GetProperty("nombreOriginal").GetString()!);
        Assert.DoesNotContain("/", a.GetProperty("nombreOriginal").GetString()!);
        var f = await Ayudas.CrearFichaAsync(c, "Nombre raro", m.GetProperty("id").GetGuid(), a.GetProperty("id").GetGuid());
        f = await Ayudas.TransicionAsync(c, f, "enviar-revision");
        f = await Ayudas.TransicionAsync(c, f, "aprobar");
        await Ayudas.TransicionAsync(c, f, "publicar");

        var r = await anonimo.GetAsync($"/api/publico/publicaciones/{f.GetProperty("id").GetGuid()}/archivos/{a.GetProperty("id").GetGuid()}/descargar");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var cd = string.Join(";", r.Content.Headers.GetValues("Content-Disposition"));
        Assert.StartsWith("attachment", cd);
        Assert.DoesNotContain("..", cd);
        Assert.DoesNotContain("\\", cd);
        Assert.Equal("nosniff", r.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("text/csv", r.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task El_limite_de_peticiones_publico_es_configurable_y_responde_429()
    {
        BaseDatosPrueba.Crear(out var nombre);
        try
        {
            using var limitada = PortalFactory.Con(nombre, 1000, limitePublico: 3);
            using var c = new ClienteApi(limitada);
            var codigos = new List<HttpStatusCode>();
            for (var i = 0; i < 5; i++)
            {
                codigos.Add((await c.GetAsync("/api/publico/publicaciones")).StatusCode);
            }

            Assert.Equal(3, codigos.Count(x => x == HttpStatusCode.OK));
            Assert.Equal(2, codigos.Count(x => x == HttpStatusCode.TooManyRequests));
            // El panel admin no comparte esa politica.
            Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync("/api/admin/modulos")).StatusCode);
        }
        finally
        {
            BaseDatosPrueba.Eliminar(nombre);
        }
    }

    // ---------- Persistencia del volumen ----------

    [Fact]
    public async Task El_archivo_persiste_al_recrear_la_api_con_el_mismo_volumen_y_base()
    {
        BaseDatosPrueba.Crear(out var nombre);
        var ruta = Path.Combine(Path.GetTempPath(), "portal-vol-" + Guid.NewGuid().ToString("N"));
        var original = Ayudas.CsvNomina("persistencia");
        Guid fichaId, archivoId;
        try
        {
            using (var primera = PortalFactory.Con(nombre, 1000, rutaArchivos: ruta))
            {
                using var c = await Ayudas.EditorAsync(primera);
                var publicada = await Ayudas.PublicadaConArchivoAsync(c, "Persistente", original);
                fichaId = publicada.Ficha;
                archivoId = publicada.Archivo;
            }

            // "Recrear el contenedor": otra instancia de la API, mismo volumen y misma base.
            using var segunda = PortalFactory.Con(nombre, 1000, rutaArchivos: ruta);
            using var anonimo = new ClienteApi(segunda);
            var r = await anonimo.GetAsync($"/api/publico/publicaciones/{fichaId}/archivos/{archivoId}/descargar");
            Assert.Equal(HttpStatusCode.OK, r.StatusCode);
            Assert.Equal(original, await r.Content.ReadAsByteArrayAsync());
        }
        finally
        {
            BaseDatosPrueba.Eliminar(nombre);
            if (Directory.Exists(ruta))
            {
                Directory.Delete(ruta, true);
            }
        }
    }

    [Fact]
    public async Task Publicar_v2_emite_auditoria_publicaciones_reemplazada_y_v1_inicial_no()
    {
        using var editor = await Ayudas.EditorAsync(fabrica);
        using var auditor = await Ayudas.EditorAsync(fabrica, Roles.AuditorUta);
        var f = await Ayudas.PublicadaAsync(editor, "Ficha reemplazo auditoria");
        var id = f.GetProperty("id").GetGuid();

        // Publicacion inicial v1: solo publicaciones.publicada, sin publicaciones.reemplazada.
        Assert.Equal(1L, await BaseDatosPrueba.EscalarAsync(fabrica.CadenaConexion,
            $"SELECT count(*) FROM auditoria_eventos WHERE entidad = 'publicaciones' AND entidad_id = '{id}' AND accion = 'publicaciones.publicada'"));
        Assert.Equal(0L, await BaseDatosPrueba.EscalarAsync(fabrica.CadenaConexion,
            $"SELECT count(*) FROM auditoria_eventos WHERE entidad = 'publicaciones' AND entidad_id = '{id}' AND accion = 'publicaciones.reemplazada'"));

        // Segunda version publicada (v2): emite publicaciones.publicada y publicaciones.reemplazada en la misma transaccion.
        f = await Ayudas.TransicionAsync(editor, f, "nueva-version");
        f = await Ayudas.TransicionAsync(editor, f, "enviar-revision");
        f = await Ayudas.TransicionAsync(editor, f, "aprobar");
        f = await Ayudas.TransicionAsync(editor, f, "publicar");
        Assert.Equal(2, f.GetProperty("versionPublicada").GetInt32());

        Assert.Equal(2L, await BaseDatosPrueba.EscalarAsync(fabrica.CadenaConexion,
            $"SELECT count(*) FROM auditoria_eventos WHERE entidad = 'publicaciones' AND entidad_id = '{id}' AND accion = 'publicaciones.publicada'"));
        Assert.Equal(1L, await BaseDatosPrueba.EscalarAsync(fabrica.CadenaConexion,
            $"SELECT count(*) FROM auditoria_eventos WHERE entidad = 'publicaciones' AND entidad_id = '{id}' AND accion = 'publicaciones.reemplazada'"));
        var detalle = (string)(await BaseDatosPrueba.EscalarAsync(fabrica.CadenaConexion,
            $"SELECT detalle FROM auditoria_eventos WHERE entidad = 'publicaciones' AND entidad_id = '{id}' AND accion = 'publicaciones.reemplazada' LIMIT 1"))!;
        Assert.Equal("version=1; reemplazada_por=2", detalle);

        var consulta = await auditor.GetAsync("/api/auditoria?accion=publicaciones.reemplazada&tamano=50");
        Assert.Equal(HttpStatusCode.OK, consulta.StatusCode);
        var items = (await consulta.LeerAsync()).GetProperty("items").EnumerateArray().ToList();
        Assert.Contains(items, x =>
            x.GetProperty("entidadId").GetString() == id.ToString()
            && x.GetProperty("detalle").GetString() == "version=1; reemplazada_por=2");
    }

    private static byte[] CsvDeTamano(int bytes)
    {
        var cabecera = "A;B\n"u8.ToArray();
        var datos = new byte[bytes];
        cabecera.CopyTo(datos, 0);
        var pos = cabecera.Length;
        var fila = "1;2\n"u8.ToArray();
        while (bytes - pos > 12)
        {
            fila.CopyTo(datos, pos);
            pos += fila.Length;
        }

        // Ultima fila de relleno exacto: "1;xxx...x\n".
        var resto = bytes - pos;
        datos[pos] = (byte)'1';
        datos[pos + 1] = (byte)';';
        for (var i = pos + 2; i < bytes - 1; i++)
        {
            datos[i] = (byte)'x';
        }

        datos[bytes - 1] = (byte)'\n';
        _ = resto;
        return datos;
    }
}
