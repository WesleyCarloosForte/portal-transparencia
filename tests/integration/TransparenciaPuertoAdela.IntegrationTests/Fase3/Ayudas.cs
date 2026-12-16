using System.Net;
using System.Text;
using System.Text.Json;
using TransparenciaPuertoAdela.Contracts.Seguridad;

namespace TransparenciaPuertoAdela.IntegrationTests.Fase3;

/// <summary>Helpers de las pruebas de la Fase 3. Todos los datos son sinteticos y ficticios.</summary>
public static class Ayudas
{
    public static byte[] CsvNomina(string marca = "") => Encoding.UTF8.GetBytes(
        "NOMBRE;CEDULA;CORREO ELECTRONICO;MONTO\n" +
        $"Ana Prueba {marca};1.111.111;ana.prueba@ejemplo.invalid;-100\n" +
        "Beto Ficticio;2.222.222;beto.ficticio@ejemplo.invalid;250\n");

    public static async Task<ClienteApi> EditorAsync(PortalFactory f, string rol = Roles.EditorPublicador)
    {
        var (email, _) = await SembradoPrueba.CrearUsuarioAsync(f, rol);
        return await SembradoPrueba.IniciarSesionAsync(f, email);
    }

    public static async Task<JsonElement> ModuloAsync(ClienteApi c, string? nombre = null)
    {
        var r = await c.PostAsync("/api/admin/modulos", new { nombre = nombre ?? "Modulo " + Guid.NewGuid().ToString("N")[..8], orden = 5 });
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return await r.LeerAsync();
    }

    public static async Task<JsonElement> SubirOkAsync(ClienteApi c, byte[]? contenido = null, string nombre = "nomina.csv",
        IDictionary<string, string>? campos = null)
    {
        var r = await c.SubirAsync(contenido ?? CsvNomina(Guid.NewGuid().ToString("N")), nombre, campos: campos);
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return await r.LeerAsync();
    }

    public static object Ficha(string titulo, Guid moduloId, Guid archivoId, int? versionEsperada = null) => new
    {
        titulo,
        resumen = "Resumen ficticio",
        referencia = "REF-1",
        procedencia = (string?)null,
        tipoDocumento = "nomina",
        dependencia = "Dependencia Ficticia",
        fechaDocumento = "2026-03-01",
        tipoPeriodo = "mensual",
        anioPeriodo = 2026,
        numeroPeriodo = 3,
        modulosIds = new[] { moduloId },
        archivos = new[] { new { archivoId, orden = 1, etiqueta = "Marzo" } },
        versionEsperada,
    };

    public static async Task<JsonElement> CrearFichaAsync(ClienteApi c, string titulo, Guid moduloId, Guid archivoId)
    {
        var r = await c.PostAsync("/api/admin/publicaciones", Ficha(titulo, moduloId, archivoId));
        Assert.Equal(HttpStatusCode.Created, r.StatusCode);
        return await r.LeerAsync();
    }

    public static async Task<JsonElement> TransicionAsync(ClienteApi c, JsonElement ficha, string accion, HttpStatusCode esperado = HttpStatusCode.OK)
    {
        var r = await c.PostAsync($"/api/admin/publicaciones/{ficha.GetProperty("id").GetGuid()}/{accion}",
            new { versionEsperada = ficha.GetProperty("tokenConcurrencia").GetInt32() });
        Assert.Equal(esperado, r.StatusCode);
        return await r.LeerAsync();
    }

    /// <summary>Crea, envia, aprueba y publica con el mismo usuario.</summary>
    public static async Task<JsonElement> PublicadaAsync(ClienteApi c, string titulo)
    {
        var m = await ModuloAsync(c);
        var a = await SubirOkAsync(c);
        var f = await CrearFichaAsync(c, titulo, m.GetProperty("id").GetGuid(), a.GetProperty("id").GetGuid());
        f = await TransicionAsync(c, f, "enviar-revision");
        f = await TransicionAsync(c, f, "aprobar");
        return await TransicionAsync(c, f, "publicar");
    }

    public static async Task<(Guid Ficha, Guid Archivo)> PublicadaConArchivoAsync(ClienteApi c, string titulo, byte[] contenido,
        string nombre = "nomina.csv", IDictionary<string, string>? campos = null)
    {
        var m = await ModuloAsync(c);
        var a = await SubirOkAsync(c, contenido, nombre, campos);
        var f = await CrearFichaAsync(c, titulo, m.GetProperty("id").GetGuid(), a.GetProperty("id").GetGuid());
        f = await TransicionAsync(c, f, "enviar-revision");
        f = await TransicionAsync(c, f, "aprobar");
        f = await TransicionAsync(c, f, "publicar");
        return (f.GetProperty("id").GetGuid(), a.GetProperty("id").GetGuid());
    }
}
