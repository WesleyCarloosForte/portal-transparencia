using TransparenciaPuertoAdela.Domain.Modulos;
using TransparenciaPuertoAdela.Domain.Publicaciones;

namespace TransparenciaPuertoAdela.IntegrationTests.Nucleo;

/// <summary>Orden por periodo/fecha, filtro por mes y opciones de filtro del listado publico. PostgreSQL real.</summary>
public class OrdenFiltrosPublicosTests
{
    private static int _seq;

    private static async Task<Publicacion> FichaAsync(
        NucleoBd.UnidadDeTrabajo u, IReadOnlyList<Modulo> modulos, string titulo, string? tipoPeriodo, int? anio, int? numero,
        DateOnly? fecha, string tipoDocumento = "nomina", bool publicar = true)
    {
        var n = Interlocked.Increment(ref _seq);
        var archivo = await NucleoBd.CrearArchivoAsync(u, "sha" + n, "clave-" + n, titulo + ".csv");
        var datos = new DatosPublicacion(titulo, null, null, null, tipoDocumento, "Dependencia Ficticia", fecha, tipoPeriodo, anio, numero);
        var p = Publicacion.Crear(datos, modulos, [new AdjuntoPublicacion(archivo, 1, null)], NucleoBd.Ana, NucleoBd.Ahora).Valor!;
        await u.Publicaciones.AgregarAsync(p, null);
        if (publicar)
        {
            await NucleoBd.PublicarAsync(u, p);
        }

        return p;
    }

    private static string[] Titulos(IEnumerable<TransparenciaPuertoAdela.Contracts.Publicaciones.PublicacionPublicaResumenDto> items) =>
        items.Select(i => i.Titulo).ToArray();

    private sealed record Escenario(NucleoBd Bd, Modulo Nominas, Modulo Resoluciones, Modulo Oculto, Modulo SoloBorrador) : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => Bd.DisposeAsync();
    }

    private static async Task<Escenario> CrearAsync()
    {
        var bd = await NucleoBd.CrearAsync();
        await using var u = bd.Nueva();
        var nominas = await NucleoBd.CrearModuloAsync(u, "Nominas", "nominas");
        var resol = await NucleoBd.CrearModuloAsync(u, "Resoluciones", "resoluciones");
        var oculto = await NucleoBd.CrearModuloAsync(u, "Oculto", "oculto", visible: false);
        var borrador = await NucleoBd.CrearModuloAsync(u, "Borrador", "solo-borrador");
        var d = (int y, int m, int dd) => (DateOnly?)new DateOnly(y, m, dd);

        await FichaAsync(u, [nominas], "A", TiposPeriodo.Mensual, 2026, 3, d(2026, 3, 1));
        await FichaAsync(u, [nominas], "B", TiposPeriodo.Mensual, 2026, 11, null);
        await FichaAsync(u, [resol], "C", TiposPeriodo.Trimestral, 2026, 4, d(2026, 10, 1), "resolucion");
        await FichaAsync(u, [nominas], "D", TiposPeriodo.Semestral, 2026, 1, null);
        await FichaAsync(u, [nominas], "E", TiposPeriodo.Anual, 2026, null, d(2026, 1, 1));
        await FichaAsync(u, [nominas], "F", TiposPeriodo.Cuatrimestral, 2026, 2, null);
        await FichaAsync(u, [nominas], "G", TiposPeriodo.Eventual, 2026, null, d(2026, 5, 15));
        await FichaAsync(u, [nominas], "H", TiposPeriodo.Eventual, 2026, null, d(2025, 7, 1));
        await FichaAsync(u, [nominas], "I", TiposPeriodo.Mensual, 2025, 12, null);
        await FichaAsync(u, [resol], "J", null, null, null, d(2024, 1, 1), "resolucion");
        await FichaAsync(u, [nominas, oculto], "K", null, null, null, null);
        await FichaAsync(u, [nominas], "L", TiposPeriodo.Trimestral, 2026, 1, null);

        // No deben filtrarse: un borrador y una retirada (anios y secciones propios).
        await FichaAsync(u, [borrador], "BORRADOR", TiposPeriodo.Mensual, 2030, 5, null, publicar: false);
        var retirada = await FichaAsync(u, [borrador], "RETIRADA", TiposPeriodo.Mensual, 2031, 6, null);
        Assert.True(retirada.Archivar(retirada.TokenConcurrencia, NucleoBd.Ana, NucleoBd.Ahora).EsOk);
        await u.Publicaciones.GuardarAsync(retirada, null);
        return new Escenario(bd, nominas, resol, oculto, borrador);
    }

    [Fact]
    public async Task Orden_por_periodo_cubre_todos_los_tipos_nulos_y_desempates()
    {
        await using var e = await CrearAsync();
        await using var r = e.Bd.Nueva();
        var res = await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(Tamano: 50));

        Assert.Equal(12, res.Total);
        // 2026: C(trim 4 = mes 12, fecha oct) , E(anual = 12, fecha ene), B(11), F(cuatr 2 = 8), D(sem 1 = 6), G(eventual may = 5),
        // A(mes 3, con fecha) antes que L(trim 1 = 3, sin fecha), H(eventual con fecha de otro anio = 0); luego 2025; luego sin periodo.
        Assert.Equal(["C", "E", "B", "F", "D", "G", "A", "L", "H", "I", "J", "K"], Titulos(res.Items));
    }

    [Fact]
    public async Task Orden_por_fecha_pone_las_fechas_primero_y_los_nulos_al_final()
    {
        await using var e = await CrearAsync();
        await using var r = e.Bd.Nueva();
        var res = await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(Tamano: 50, Orden: "fecha"));

        Assert.Equal(["C", "G", "A", "E", "H", "J"], Titulos(res.Items.Take(6)));
        // Sin fecha: primero los de 2026 (B, D, F, L en cualquier orden estable), luego 2025 (I), luego sin periodo (K).
        Assert.Equal(["B", "D", "F", "L"], Titulos(res.Items.Skip(6).Take(4)).Order().ToArray());
        Assert.Equal(["I", "K"], Titulos(res.Items.Skip(10)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("periodo")]
    [InlineData("fecha")]
    public async Task El_orden_es_estable_entre_paginas(string? orden)
    {
        await using var e = await CrearAsync();
        await using var r = e.Bd.Nueva();
        var completo = Titulos((await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(Tamano: 50, Orden: orden))).Items);
        var porPaginas = new List<string>();
        for (var pagina = 1; pagina <= 4; pagina++)
        {
            porPaginas.AddRange(Titulos((await r.Publicaciones.BuscarPublicasAsync(
                new FiltroPublicacionesPublicas(Pagina: pagina, Tamano: 3, Orden: orden))).Items));
        }

        Assert.Equal(completo, porPaginas);
        Assert.Equal(12, porPaginas.Distinct().Count());
    }

    [Fact]
    public async Task El_filtro_mes_solo_trae_periodos_mensuales_con_ese_numero()
    {
        await using var e = await CrearAsync();
        await using var r = e.Bd.Nueva();
        Assert.Equal(["A"], Titulos((await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(Mes: 3))).Items));
        Assert.Equal(["B"], Titulos((await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(Mes: 11))).Items));
        // El trimestral numero 1 (L) y el semestral numero 1 (D) no cuentan como "mes 1".
        Assert.Equal(0, (await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(Mes: 1))).Total);
        Assert.Equal(["I"], Titulos((await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(Mes: 12))).Items));
    }

    [Fact]
    public async Task El_resumen_trae_los_archivos_en_orden_y_nada_de_borradores_ni_retiradas()
    {
        await using var e = await CrearAsync();
        await using var r = e.Bd.Nueva();
        var res = await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(Tamano: 50));
        Assert.All(res.Items, i => Assert.Single(i.Archivos));
        Assert.Equal("A.csv", res.Items.Single(i => i.Titulo == "A").Archivos[0].Nombre);
        Assert.DoesNotContain(res.Items, i => i.Titulo is "BORRADOR" or "RETIRADA");
        Assert.Equal(0, (await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(ModuloSlug: "solo-borrador"))).Total);
    }

    [Fact]
    public async Task Los_filtros_cuentan_con_los_demas_filtros_y_sin_el_propio_y_omiten_lo_no_publico()
    {
        await using var e = await CrearAsync();
        await using var r = e.Bd.Nueva();

        var todos = await r.Publicaciones.ObtenerFiltrosPublicosAsync(new FiltroPublicacionesPublicas());
        Assert.Equal([(2026, 9), (2025, 1)], todos.Anios.Select(a => (a.Valor, a.Total)).ToArray());
        Assert.Equal([(3, 1), (11, 1), (12, 1)], todos.Meses.Select(m => (m.Valor, m.Total)).ToArray());
        Assert.Equal([("nomina", 10), ("resolucion", 2)], todos.Tipos.Select(t => (t.Valor, t.Total)).ToArray());
        // Orden de modulos (orden, nombre); el oculto y el que solo tiene borrador/retirada no aparecen.
        Assert.Equal([("nominas", 10), ("resoluciones", 2)], todos.Secciones.Select(s => (s.Slug, s.Total)).ToArray());
        Assert.Equal("Nominas", todos.Secciones[0].Nombre);

        // Con mes=3: anios/tipos/secciones se reducen; meses no aplica su propio filtro.
        var mes3 = await r.Publicaciones.ObtenerFiltrosPublicosAsync(new FiltroPublicacionesPublicas(Mes: 3));
        Assert.Equal([(2026, 1)], mes3.Anios.Select(a => (a.Valor, a.Total)).ToArray());
        Assert.Equal(3, mes3.Meses.Count);
        Assert.Equal([("nomina", 1)], mes3.Tipos.Select(t => (t.Valor, t.Total)).ToArray());
        Assert.Equal([("nominas", 1)], mes3.Secciones.Select(s => (s.Slug, s.Total)).ToArray());

        // Con anio=2025: anios sigue mostrando ambos; tipos y secciones se reducen.
        var a2025 = await r.Publicaciones.ObtenerFiltrosPublicosAsync(new FiltroPublicacionesPublicas(AnioPeriodo: 2025));
        Assert.Equal(2, a2025.Anios.Count);
        Assert.Equal([(12, 1)], a2025.Meses.Select(m => (m.Valor, m.Total)).ToArray());
        Assert.Equal([("nominas", 1)], a2025.Secciones.Select(s => (s.Slug, s.Total)).ToArray());

        // Con la seccion resoluciones: las secciones siguen mostrando todas las que tienen documentos.
        var resol = await r.Publicaciones.ObtenerFiltrosPublicosAsync(new FiltroPublicacionesPublicas(ModuloSlug: "resoluciones"));
        Assert.Equal(2, resol.Secciones.Count);
        Assert.Equal([("resolucion", 2)], resol.Tipos.Select(t => (t.Valor, t.Total)).ToArray());

        // Busqueda de texto sin resultados: listas vacias.
        var nada = await r.Publicaciones.ObtenerFiltrosPublicosAsync(new FiltroPublicacionesPublicas(Q: "zzzinexistente"));
        Assert.Empty(nada.Anios);
        Assert.Empty(nada.Secciones);
    }
}
