using TransparenciaPuertoAdela.Domain.Archivos;
using TransparenciaPuertoAdela.Domain.Modulos;
using TransparenciaPuertoAdela.Domain.Publicaciones;

namespace TransparenciaPuertoAdela.UnitTests.Dominio;

/// <summary>Datos sinteticos ficticios para las pruebas del nucleo.</summary>
internal static class Datos
{
    public static readonly DateTimeOffset Ahora = new(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);
    public static readonly ActorPublicacion Ana = new(Guid.Parse("11111111-1111-1111-1111-111111111111"), "ana@prueba.invalid");
    public static readonly ActorPublicacion Beto = new(Guid.Parse("22222222-2222-2222-2222-222222222222"), "beto@prueba.invalid");

    public static DatosPublicacion Ficha(string titulo = "Nomina de prueba marzo", string? tipo = TiposPeriodo.Mensual,
        int? anio = 2026, int? numero = 3) =>
        new(titulo, "Resumen ficticio", "REF-0001", "Procedencia ficticia", "nomina", "Dependencia Ficticia",
            new DateOnly(2026, 3, 1), tipo, anio, numero);

    public static Modulo ModuloActivo(string nombre = "Nominas") =>
        Modulo.Crear(null, null, nombre, null, 1, true, Ana.Id, Ahora).Valor!;

    public static Archivo ArchivoCsv(string nombre = "nomina.csv") =>
        Archivo.Crear(new string('a', 64), "clave-aleatoria-1", nombre, "text/csv", TiposArchivo.Csv, 120,
            Codificaciones.Utf8, Ana.Id, Ahora).Valor!;

    public static Publicacion NuevaFicha(ActorPublicacion? actor = null)
    {
        var r = Publicacion.Crear(Ficha(), [ModuloActivo()], [new AdjuntoPublicacion(ArchivoCsv(), 1, "Marzo")],
            actor ?? Ana, Ahora);
        return r.Valor!;
    }

    /// <summary>Lleva la ficha hasta publicada con el mismo usuario (D2: sin regla de dos personas).</summary>
    public static Publicacion Publicada(ActorPublicacion? actor = null)
    {
        var a = actor ?? Ana;
        var p = NuevaFicha(a);
        Assert.True(p.EnviarRevision(p.TokenConcurrencia, a, Ahora).EsOk);
        Assert.True(p.Aprobar(p.TokenConcurrencia, a, Ahora).EsOk);
        Assert.True(p.Publicar(p.TokenConcurrencia, a, Ahora).EsOk);
        return p;
    }
}
