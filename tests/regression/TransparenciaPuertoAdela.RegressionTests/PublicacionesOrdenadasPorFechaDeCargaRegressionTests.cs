using TransparenciaPuertoAdela.Domain.Publicaciones;
using TransparenciaPuertoAdela.IntegrationTests.Nucleo;

namespace TransparenciaPuertoAdela.RegressionTests;

/// <summary>
/// Regresion F-FRONT-ORDEN. Antes, el listado publico ordenaba por la fecha en que el documento se cargo al portal
/// (publicado_en_utc desc), por eso los meses salian mezclados segun cuando se subio cada archivo. Ahora ordena por el
/// anio del periodo y el mes (de cierre) del periodo, sin importar el momento de carga. PostgreSQL real.
/// </summary>
public class PublicacionesOrdenadasPorFechaDeCargaRegressionTests
{
    [Fact]
    public async Task Los_meses_salen_por_periodo_y_no_por_el_momento_en_que_se_cargaron()
    {
        await using var bd = await NucleoBd.CrearAsync();
        await using var u = bd.Nueva();
        var modulo = await NucleoBd.CrearModuloAsync(u, "Nominas", "nominas");
        // Se cargan en este orden (el ultimo cargado es el de enero y el penultimo el de un anio anterior).
        var cargas = new (string Titulo, int Anio, int Mes)[]
        {
            ("Marzo 2026", 2026, 3), ("Diciembre 2025", 2025, 12), ("Enero 2026", 2026, 1), ("Febrero 2026", 2026, 2),
        };
        var dia = 0;
        foreach (var (titulo, anio, mes) in cargas)
        {
            var ahora = NucleoBd.Ahora.AddDays(dia++);
            var archivo = await NucleoBd.CrearArchivoAsync(u, "sha-" + titulo, "clave-" + titulo, titulo + ".csv");
            var datos = new DatosPublicacion(titulo, null, null, null, "nomina", null, null, TiposPeriodo.Mensual, anio, mes);
            var p = Publicacion.Crear(datos, [modulo], [new AdjuntoPublicacion(archivo, 1, null)], NucleoBd.Ana, ahora).Valor!;
            await u.Publicaciones.AgregarAsync(p, null);
            Assert.True(p.EnviarRevision(p.TokenConcurrencia, NucleoBd.Ana, ahora).EsOk);
            await u.Publicaciones.GuardarAsync(p, null);
            Assert.True(p.Aprobar(p.TokenConcurrencia, NucleoBd.Ana, ahora).EsOk);
            await u.Publicaciones.GuardarAsync(p, null);
            Assert.True(p.Publicar(p.TokenConcurrencia, NucleoBd.Ana, ahora).EsOk);
            await u.Publicaciones.GuardarAsync(p, null);
        }

        await using var r = bd.Nueva();
        var res = await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas());
        Assert.Equal(["Marzo 2026", "Febrero 2026", "Enero 2026", "Diciembre 2025"], res.Items.Select(i => i.Titulo).ToArray());
    }
}
