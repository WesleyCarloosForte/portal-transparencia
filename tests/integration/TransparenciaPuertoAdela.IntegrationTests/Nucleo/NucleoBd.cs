using Microsoft.EntityFrameworkCore;
using TransparenciaPuertoAdela.Domain.Archivos;
using TransparenciaPuertoAdela.Domain.Modulos;
using TransparenciaPuertoAdela.Domain.Publicaciones;
using TransparenciaPuertoAdela.Persistence;
using TransparenciaPuertoAdela.Persistence.Archivos;
using TransparenciaPuertoAdela.Persistence.Migracion;
using TransparenciaPuertoAdela.Persistence.Modulos;
using TransparenciaPuertoAdela.Persistence.Publicaciones;

namespace TransparenciaPuertoAdela.IntegrationTests.Nucleo;

/// <summary>BD PostgreSQL real y efimera con las migraciones aplicadas; da "unidades de trabajo" independientes (un contexto cada una).</summary>
public sealed class NucleoBd : IAsyncDisposable
{
    public static readonly DateTimeOffset Ahora = new(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);
    public static readonly ActorPublicacion Ana = new(Guid.Parse("11111111-1111-1111-1111-111111111111"), "ana@prueba.invalid");
    public static readonly ActorPublicacion Beto = new(Guid.Parse("22222222-2222-2222-2222-222222222222"), "beto@prueba.invalid");

    private readonly string _nombre;

    private NucleoBd(string nombre, string cadena)
    {
        _nombre = nombre;
        Cadena = cadena;
    }

    public string Cadena { get; }

    public static async Task<NucleoBd> CrearAsync()
    {
        var cadena = BaseDatosPrueba.Crear(out var nombre);
        var bd = new NucleoBd(nombre, cadena);
        await using var db = bd.NuevoContexto();
        await db.AplicarMigracionesAsync();
        return bd;
    }

    public PortalDbContext NuevoContexto() =>
        new(new DbContextOptionsBuilder<PortalDbContext>().UseNpgsql(Cadena).Options);

    public UnidadDeTrabajo Nueva() => new(NuevoContexto());

    public ValueTask DisposeAsync()
    {
        BaseDatosPrueba.Eliminar(_nombre);
        return ValueTask.CompletedTask;
    }

    public sealed class UnidadDeTrabajo(PortalDbContext db) : IAsyncDisposable
    {
        public PortalDbContext Db { get; } = db;
        public IModuloRepositorio Modulos { get; } = new ModuloRepositorio(db, TimeProvider.System);
        public IArchivoRepositorio Archivos { get; } = new ArchivoRepositorio(db, TimeProvider.System);
        public IPublicacionRepositorio Publicaciones { get; } = new PublicacionRepositorio(db, TimeProvider.System);

        public ValueTask DisposeAsync() => Db.DisposeAsync();
    }

    public static async Task<Modulo> CrearModuloAsync(UnidadDeTrabajo u, string nombre = "Nominas", string? slug = null,
        bool visible = true)
    {
        var m = Modulo.Crear(null, slug, nombre, null, 1, visible, Ana.Id, Ahora).Valor!;
        await u.Modulos.AgregarAsync(m, null);
        return m;
    }

    public static async Task<Archivo> CrearArchivoAsync(UnidadDeTrabajo u, string sha = "a", string storageKey = "clave-1",
        string nombre = "nomina.csv", Guid? dueno = null)
    {
        var a = Archivo.Crear(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(sha))), storageKey, nombre, "text/csv", TiposArchivo.Csv, 100,
            Codificaciones.Utf8, dueno ?? Ana.Id, Ahora).Valor!;
        await u.Archivos.AgregarAsync(a, null);
        return a;
    }

    public static DatosPublicacion Ficha(string titulo = "Nómina de funcionarios", string? resumen = "Resumen ficticio") =>
        new(titulo, resumen, "REF-1", null, "nomina", "Dependencia Ficticia", new DateOnly(2026, 3, 1),
            TiposPeriodo.Mensual, 2026, 3);

    public static async Task<Publicacion> CrearFichaAsync(UnidadDeTrabajo u, Modulo modulo, Archivo archivo,
        string titulo = "Nómina de funcionarios", ActorPublicacion? actor = null)
    {
        var p = Publicacion.Crear(Ficha(titulo), [modulo], [new AdjuntoPublicacion(archivo, 1, "Marzo")],
            actor ?? Ana, Ahora).Valor!;
        await u.Publicaciones.AgregarAsync(p, null);
        return p;
    }

    /// <summary>Crea y lleva la ficha hasta publicada con el mismo usuario.</summary>
    public static async Task<Publicacion> PublicarAsync(UnidadDeTrabajo u, Publicacion p, ActorPublicacion? actor = null)
    {
        var a = actor ?? Ana;
        Assert.True(p.EnviarRevision(p.TokenConcurrencia, a, Ahora).EsOk);
        await u.Publicaciones.GuardarAsync(p, null);
        Assert.True(p.Aprobar(p.TokenConcurrencia, a, Ahora).EsOk);
        await u.Publicaciones.GuardarAsync(p, null);
        Assert.True(p.Publicar(p.TokenConcurrencia, a, Ahora).EsOk);
        await u.Publicaciones.GuardarAsync(p, null);
        return p;
    }
}
