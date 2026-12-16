using TransparenciaPuertoAdela.Domain.Modulos;
using TransparenciaPuertoAdela.Domain.Publicaciones;
using TransparenciaPuertoAdela.IntegrationTests.Nucleo;

namespace TransparenciaPuertoAdela.RegressionTests;

/// <summary>
/// Regresion: una publicacion solo es publica si pertenece al menos a un modulo activo y visible. Antes, ocultar o archivar
/// un modulo no ocultaba sus fichas en el listado, el detalle, la descarga, los filtros ni los conteos, y moduloSlug de un
/// modulo oculto las devolvia. PostgreSQL real.
/// </summary>
public class ModuloOcultoNoEsPublicoRegressionTests
{
    private sealed record Escenario(
        Publicacion Visible, Publicacion SoloOculta, Publicacion Mixta, Publicacion Borrador, Publicacion Retirada,
        Publicacion MesDeOculto, Publicacion MesVisible, Guid ArchivoOcultaId, Guid ArchivoVisibleId);

    private static async Task<Escenario> ArmarAsync(NucleoBd bd, bool archivarEnVezDeOcultar)
    {
        await using var u = bd.Nueva();
        var visible = await NucleoBd.CrearModuloAsync(u, "Nominas", "nominas");
        var oculto = await NucleoBd.CrearModuloAsync(u, "Reservado", "reservado");

        async Task<Publicacion> Ficha(string titulo, int mes, params Modulo[] modulos)
        {
            var archivo = await NucleoBd.CrearArchivoAsync(u, "sha-" + titulo, "clave-" + titulo, titulo + ".csv");
            var datos = new DatosPublicacion(titulo, null, null, null, "nomina", null, null, TiposPeriodo.Mensual, 2026, mes);
            var p = Publicacion.Crear(datos, modulos, [new AdjuntoPublicacion(archivo, 1, null)], NucleoBd.Ana, NucleoBd.Ahora).Valor!;
            await u.Publicaciones.AgregarAsync(p, null);
            return p;
        }

        var fVisible = await NucleoBd.PublicarAsync(u, await Ficha("Visible", 1, visible));
        var fSoloOculta = await NucleoBd.PublicarAsync(u, await Ficha("Solo oculta", 2, oculto));
        var fMixta = await NucleoBd.PublicarAsync(u, await Ficha("Mixta", 3, visible, oculto));
        var fBorrador = await Ficha("Borrador", 4, visible);
        var fRetirada = await NucleoBd.PublicarAsync(u, await Ficha("Retirada", 5, visible));
        Assert.True(fRetirada.Archivar(fRetirada.TokenConcurrencia, NucleoBd.Ana, NucleoBd.Ahora).EsOk);
        await u.Publicaciones.GuardarAsync(fRetirada, null);
        var fMesOculto = await NucleoBd.PublicarAsync(u, await Ficha("Mes oculto", 6, oculto));
        var fMesVisible = await NucleoBd.PublicarAsync(u, await Ficha("Mes visible", 6, visible));

        // El modulo se oculta (o archiva) DESPUES de publicar: las fichas ya tienen su version publicada.
        if (archivarEnVezDeOcultar)
        {
            Assert.True(oculto.Archivar(oculto.TokenConcurrencia, NucleoBd.Ana.Id, NucleoBd.Ahora, "prueba").EsOk);
        }
        else
        {
            Assert.True(oculto.Actualizar(null, oculto.Slug, oculto.Nombre, null, oculto.Orden, false, oculto.TokenConcurrencia, false).EsOk);
        }

        await u.Modulos.GuardarAsync(oculto, null);
        return new Escenario(fVisible, fSoloOculta, fMixta, fBorrador, fRetirada, fMesOculto, fMesVisible,
            fSoloOculta.Archivos.Single().ArchivoId, fVisible.Archivos.Single().ArchivoId);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Una_ficha_solo_de_modulos_ocultos_o_archivados_no_es_publica_en_ninguna_vista(bool archivar)
    {
        await using var bd = await NucleoBd.CrearAsync();
        var e = await ArmarAsync(bd, archivar);
        await using var r = bd.Nueva();
        var repo = r.Publicaciones;

        // Lista: la ficha de solo-oculto desaparece; la mixta queda y no muestra el modulo oculto; la retirada sigue en la lista de publicadas.
        var lista = await repo.BuscarPublicasAsync(new FiltroPublicacionesPublicas());
        var titulos = lista.Items.Select(i => i.Titulo).ToArray();
        Assert.DoesNotContain("Solo oculta", titulos);
        Assert.DoesNotContain("Mes oculto", titulos);
        Assert.DoesNotContain("Borrador", titulos);
        Assert.Contains("Visible", titulos);
        Assert.Contains("Mixta", titulos);
        Assert.Equal(titulos.Length, lista.Total);
        Assert.All(lista.Items, i => Assert.DoesNotContain(i.Modulos, m => m.Slug == "reservado"));

        // Detalle y descarga.
        Assert.Null(await repo.ObtenerPublicaAsync(e.SoloOculta.SlugId));
        Assert.Null(await repo.ObtenerPublicaAsync(e.SoloOculta.Id.ToString()));
        Assert.Null(await repo.ObtenerArchivoPublicoAsync(e.SoloOculta.Id, e.ArchivoOcultaId));
        var mixta = await repo.ObtenerPublicaAsync(e.Mixta.SlugId);
        Assert.NotNull(mixta);
        Assert.Equal(["nominas"], mixta!.Modulos.Select(m => m.Slug).ToArray());
        Assert.NotNull(await repo.ObtenerArchivoPublicoAsync(e.Visible.Id, e.ArchivoVisibleId));

        // moduloSlug de un modulo oculto no devuelve nada, ni siquiera la ficha mixta.
        Assert.Equal(0, (await repo.BuscarPublicasAsync(new FiltroPublicacionesPublicas(ModuloSlug: "reservado"))).Total);

        // Filtros y conteos: solo se cuentan fichas visibles; no aparece la seccion oculta.
        var filtros = await repo.ObtenerFiltrosPublicosAsync(new FiltroPublicacionesPublicas());
        Assert.DoesNotContain(filtros.Secciones, s => s.Slug == "reservado");
        var nominas = Assert.Single(filtros.Secciones, s => s.Slug == "nominas");
        Assert.Equal(lista.Total, nominas.Total);
        Assert.Equal(lista.Total, filtros.Anios.Sum(a => a.Total));
        var mes6 = filtros.Meses.Single(m => m.Valor == 6);
        Assert.Equal(1, mes6.Total); // solo "Mes visible"
    }

    [Fact]
    public async Task Borrador_y_retirada_se_combinan_con_excluirModuloSlug_orden_y_mes()
    {
        await using var bd = await NucleoBd.CrearAsync();
        var e = await ArmarAsync(bd, archivarEnVezDeOcultar: false);
        await using var r = bd.Nueva();
        var repo = r.Publicaciones;

        // Mes 4 es solo el borrador y mes 6 tiene una ficha oculta y otra visible.
        Assert.Equal(0, (await repo.BuscarPublicasAsync(new FiltroPublicacionesPublicas(Mes: 4))).Total);
        var mes6 = await repo.BuscarPublicasAsync(new FiltroPublicacionesPublicas(Mes: 6));
        Assert.Equal(["Mes visible"], mes6.Items.Select(i => i.Titulo).ToArray());

        // Excluir el modulo visible deja solo lo que no pertenece a el: nada, porque lo demas es oculto o no publico.
        Assert.Equal(0, (await repo.BuscarPublicasAsync(new FiltroPublicacionesPublicas(ExcluirModuloSlug: "nominas"))).Total);
        // Excluir el oculto no resucita nada: la mixta tiene ademas el modulo oculto y por eso sale de la lista.
        var sinOculto = await repo.BuscarPublicasAsync(new FiltroPublicacionesPublicas(ExcluirModuloSlug: "reservado", Orden: OrdenPublicaciones.Fecha));
        Assert.DoesNotContain(sinOculto.Items, i => i.Titulo is "Solo oculta" or "Mes oculto" or "Mixta" or "Borrador");

        // La retirada sigue en el listado con su aviso (D5) pero la descarga no se sirve.
        var retirada = await repo.ObtenerPublicaAsync(e.Retirada.SlugId);
        Assert.NotNull(retirada);
        Assert.Equal("retirada", retirada!.Estado);
        Assert.Empty(retirada.Archivos);

        // Orden por periodo con todo mezclado: solo visibles, de mes mas reciente a mas antiguo.
        var orden = await repo.BuscarPublicasAsync(new FiltroPublicacionesPublicas(Orden: OrdenPublicaciones.Periodo));
        Assert.Equal(["Mes visible", "Mixta", "Visible"], orden.Items.Select(i => i.Titulo).Where(t => t != "Retirada").ToArray());
        Assert.DoesNotContain(orden.Items, i => i.Titulo == "Borrador");
        Assert.Equal(orden.Items.Count, orden.Total);
    }
}
