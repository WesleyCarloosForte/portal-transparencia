using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore;
using TransparenciaPuertoAdela.Domain.Casos;
using TransparenciaPuertoAdela.Domain.Modulos;
using TransparenciaPuertoAdela.Domain.Publicaciones;
using TransparenciaPuertoAdela.Persistence.Migracion;
using TransparenciaPuertoAdela.Persistence.Siembra;

namespace TransparenciaPuertoAdela.IntegrationTests.Nucleo;

/// <summary>Grupos de modulos (submenus): filtro por padre con descendientes, visibilidad, totales y migracion de datos. PostgreSQL real.</summary>
public class SubmenusModulosTests
{
    private const string Migracion = "20261218120000_GruposDeModulos";
    private const string Anterior = "20261216200000_ContenidosInstitucionales";

    private static async Task<Modulo> ModuloAsync(NucleoBd.UnidadDeTrabajo u, string slug, Guid? padre = null, bool visible = true)
    {
        var m = Modulo.Crear(padre, slug, slug, null, 1, visible, NucleoBd.Ana.Id, NucleoBd.Ahora).Valor!;
        await u.Modulos.AgregarAsync(m, null);
        return m;
    }

    private static async Task<Publicacion> FichaAsync(NucleoBd.UnidadDeTrabajo u, string titulo, params Modulo[] modulos)
    {
        var archivo = await NucleoBd.CrearArchivoAsync(u, "sha-" + titulo, "clave-" + titulo, titulo + ".csv");
        var datos = new DatosPublicacion(titulo, null, null, null, "nomina", null, null, TiposPeriodo.Mensual, 2026, 1);
        var p = Publicacion.Crear(datos, modulos, [new AdjuntoPublicacion(archivo, 1, null)], NucleoBd.Ana, NucleoBd.Ahora).Valor!;
        await u.Publicaciones.AgregarAsync(p, null);
        return await NucleoBd.PublicarAsync(u, p);
    }

    private static string[] Titulos(IEnumerable<TransparenciaPuertoAdela.Contracts.Publicaciones.PublicacionPublicaResumenDto> i) =>
        i.Select(x => x.Titulo).Order().ToArray();

    [Fact]
    public async Task El_padre_incluye_publicaciones_de_hijos_y_nietos_sin_duplicar_y_con_total_correcto()
    {
        await using var bd = await NucleoBd.CrearAsync();
        await using (var u = bd.Nueva())
        {
            var padre = await ModuloAsync(u, "padre");
            var hijo1 = await ModuloAsync(u, "hijo-1", padre.Id);
            var hijo2 = await ModuloAsync(u, "hijo-2", padre.Id);
            var nieto = await ModuloAsync(u, "nieto", hijo1.Id);
            var aparte = await ModuloAsync(u, "aparte");
            await FichaAsync(u, "En padre", padre);
            await FichaAsync(u, "En hijo1", hijo1);
            await FichaAsync(u, "En nieto", nieto);
            await FichaAsync(u, "En ambos hijos", hijo1, hijo2); // una sola vez
            await FichaAsync(u, "En padre e hijo", padre, hijo1); // una sola vez
            await FichaAsync(u, "Aparte", aparte);
        }

        await using var r = bd.Nueva();
        var res = await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(ModuloSlug: "padre", Tamano: 50));
        Assert.Equal(["En ambos hijos", "En hijo1", "En nieto", "En padre", "En padre e hijo"], Titulos(res.Items));
        Assert.Equal(5, res.Total);

        Assert.Equal(["En nieto"], Titulos((await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(ModuloSlug: "nieto"))).Items));
        Assert.Equal(4, (await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(ModuloSlug: "hijo-1"))).Total);
        Assert.Equal(1, (await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(ModuloSlug: "aparte"))).Total);

        // Paginacion sobre el subarbol: el total no se duplica.
        var pag = await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(ModuloSlug: "padre", Pagina: 2, Tamano: 2));
        Assert.Equal(5, pag.Total);
        Assert.Equal(2, pag.Items.Count);

        // Filtros del padre: opciones y conteos sobre el mismo conjunto.
        var filtros = await r.Publicaciones.ObtenerFiltrosPublicosAsync(new FiltroPublicacionesPublicas(ModuloSlug: "padre"));
        Assert.Equal(5, filtros.Anios.Single().Total);

        // exclusion: coincidencia exacta, como antes (excluir el padre no excluye a los hijos).
        var sinPadre = await r.Publicaciones.BuscarPublicasAsync(
            new FiltroPublicacionesPublicas(ModuloSlug: "padre", ExcluirModuloSlug: "padre", Tamano: 50));
        Assert.Equal(["En ambos hijos", "En hijo1", "En nieto"], Titulos(sinPadre.Items));
        var sinHijo = await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(ExcluirModuloSlug: "hijo-1", Tamano: 50));
        Assert.DoesNotContain("En hijo1", Titulos(sinHijo.Items));
        Assert.Contains("En padre", Titulos(sinHijo.Items));
    }

    [Fact]
    public async Task Un_hijo_oculto_no_aporta_al_padre_y_un_hijo_de_padre_oculto_no_se_alcanza_a_traves_del_padre()
    {
        await using var bd = await NucleoBd.CrearAsync();
        await using (var u = bd.Nueva())
        {
            var padre = await ModuloAsync(u, "padre");
            var hijoOculto = await ModuloAsync(u, "hijo-oculto", padre.Id);
            var hijoVisible = await ModuloAsync(u, "hijo-visible", padre.Id);
            var nietoDeOculto = await ModuloAsync(u, "nieto-de-oculto", hijoOculto.Id);
            var padreOculto = await ModuloAsync(u, "padre-oculto", visible: false);
            var hijoDePadreOculto = await ModuloAsync(u, "hijo-de-padre-oculto", padreOculto.Id);
            await FichaAsync(u, "Solo hijo oculto", hijoOculto);
            await FichaAsync(u, "Solo nieto de oculto", nietoDeOculto);
            await FichaAsync(u, "Hijo visible", hijoVisible);
            await FichaAsync(u, "Solo padre oculto", padreOculto);
            await FichaAsync(u, "Hijo de padre oculto", hijoDePadreOculto);
            hijoOculto.Actualizar(padre.Id, hijoOculto.Slug, hijoOculto.Nombre, null, 1, false, hijoOculto.TokenConcurrencia, false);
            await u.Modulos.GuardarAsync(hijoOculto, null);
        }

        await using var r = bd.Nueva();
        var padre1 = await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(ModuloSlug: "padre", Tamano: 50));
        Assert.Equal(["Hijo visible"], Titulos(padre1.Items)); // ni el hijo oculto ni su nieto visible
        Assert.Equal(0, (await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(ModuloSlug: "padre-oculto"))).Total);
        Assert.Equal(0, (await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(ModuloSlug: "hijo-oculto"))).Total);
        Assert.Equal(["Hijo de padre oculto"],
            Titulos((await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(ModuloSlug: "hijo-de-padre-oculto"))).Items));
        Assert.Equal(0, (await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(ModuloSlug: "no-existe"))).Total);
        var filtros = await r.Publicaciones.ObtenerFiltrosPublicosAsync(new FiltroPublicacionesPublicas(ModuloSlug: "padre-oculto"));
        Assert.Empty(filtros.Anios);
    }

    [Fact]
    public async Task Los_totales_de_modulos_coinciden_con_el_listado_y_el_padre_publico_no_queda_colgante()
    {
        await using var bd = await NucleoBd.CrearAsync();
        await using (var u = bd.Nueva())
        {
            var abuelo = await ModuloAsync(u, "abuelo");
            var padreOculto = await ModuloAsync(u, "padre-oculto", abuelo.Id, visible: false);
            var hijo = await ModuloAsync(u, "hijo", padreOculto.Id);
            var huerfano = await ModuloAsync(u, "huerfano-de-oculto", (await ModuloAsync(u, "otro-oculto", null, false)).Id);
            await ModuloAsync(u, "vacio");
            await FichaAsync(u, "A1", abuelo);
            await FichaAsync(u, "H1", hijo);
            await FichaAsync(u, "H2", hijo, abuelo); // una sola vez en abuelo
            await FichaAsync(u, "X1", huerfano);
        }

        await using var r = bd.Nueva();
        var publicos = await r.Modulos.ListarPublicosAsync();
        var padres = await r.Modulos.ObtenerMapaPadresAsync();
        var totales = await r.Publicaciones.TotalesPublicosPorModuloAsync();
        var dtos = ModuloMapeo.ADtosPublicos(publicos, padres, totales).ToDictionary(d => d.Slug);

        Assert.DoesNotContain("padre-oculto", dtos.Keys);
        var ids = dtos.Values.Select(d => d.Id).ToHashSet();
        Assert.All(dtos.Values, d => Assert.True(d.ParentId is null || ids.Contains(d.ParentId.Value)));
        Assert.Equal(dtos["abuelo"].Id, dtos["hijo"].ParentId); // salta al ancestro publico mas cercano
        Assert.Null(dtos["huerfano-de-oculto"].ParentId);
        Assert.Null(dtos["abuelo"].ParentId);

        foreach (var d in dtos.Values)
        {
            var listado = await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(ModuloSlug: d.Slug));
            Assert.Equal(listado.Total, d.TotalPublicaciones);
        }

        Assert.Equal(2, dtos["abuelo"].TotalPublicaciones); // A1 y H2; H1 (hijo cuelga de un padre oculto) no se alcanza
        Assert.Equal(2, dtos["hijo"].TotalPublicaciones);
        Assert.Equal(0, dtos["vacio"].TotalPublicaciones);

        // Seccion de filtros: mismo conteo que el total del modulo.
        var secciones = (await r.Publicaciones.ObtenerFiltrosPublicosAsync(new FiltroPublicacionesPublicas())).Secciones;
        Assert.Equal(dtos["abuelo"].TotalPublicaciones, secciones.Single(s => s.Slug == "abuelo").Total);
    }

    [Fact]
    public async Task La_migracion_crea_los_grupos_en_base_vacia_sin_fallar_y_es_idempotente()
    {
        await using var bd = await NucleoBd.CrearAsync();
        await using var db = bd.NuevoContexto();
        Assert.False(db.Database.HasPendingModelChanges());
        Assert.Contains(Migracion, await db.Database.GetAppliedMigrationsAsync());
        Assert.Equal(["leyes-de-transparencia", "normativa-y-documentos", "rendicion-y-control"],
            await db.Modulos.Select(m => m.Slug).OrderBy(s => s).ToArrayAsync());
        Assert.All(await db.Modulos.ToListAsync(), m => Assert.Null(m.ParentId));

        // El sembrador (despues de migrar) deja "nominas" bajo rendicion-y-control; no se repite.
        await SembradorModulos.EjecutarAsync(db, TimeProvider.System);
        await SembradorModulos.EjecutarAsync(db, TimeProvider.System);
        var grupo = await db.Modulos.SingleAsync(m => m.Slug == "rendicion-y-control");
        Assert.Equal(grupo.Id, (await db.Modulos.SingleAsync(m => m.Slug == "nominas")).ParentId);
        Assert.Equal(4, await db.Modulos.CountAsync());
    }

    [Fact]
    public async Task La_migracion_asigna_padre_solo_a_modulos_existentes_sin_padre_y_no_pisa_ni_duplica()
    {
        var cadena = BaseDatosPrueba.Crear(out var nombre);
        try
        {
            await using (var previo = Contexto(cadena))
            {
                await previo.GetService<Microsoft.EntityFrameworkCore.Migrations.IMigrator>().MigrateAsync(Anterior);
            }

            string Insert(string slug, string? parentSql = null) =>
                $"INSERT INTO modulos (id, parent_id, slug, nombre, orden, visible, activo, token_concurrencia, creado_en_utc, creado_por) " +
                $"VALUES (gen_random_uuid(), {parentSql ?? "NULL"}, '{slug}', '{slug}', 1, true, true, 1, now(), gen_random_uuid())";

            await BaseDatosPrueba.EjecutarAsync(cadena, Insert("nominas"));
            await BaseDatosPrueba.EjecutarAsync(cadena, Insert("fonacide"));
            await BaseDatosPrueba.EjecutarAsync(cadena, Insert("ley-5189-2014"));
            await BaseDatosPrueba.EjecutarAsync(cadena, Insert("noticias-y-actividades"));
            await BaseDatosPrueba.EjecutarAsync(cadena, Insert("modulo-propio"));
            // El administrador ya habia puesto ley-5282 bajo un padre propio: no se pisa.
            await BaseDatosPrueba.EjecutarAsync(cadena, Insert("mi-carpeta"));
            await BaseDatosPrueba.EjecutarAsync(cadena, Insert("ley-5282-2014", "(SELECT id FROM modulos WHERE slug = 'mi-carpeta')"));
            // Un grupo ya existente con ese slug no se duplica.
            await BaseDatosPrueba.EjecutarAsync(cadena, Insert("leyes-de-transparencia"));

            await using (var db = Contexto(cadena))
            {
                await db.AplicarMigracionesAsync();
                Assert.Contains(Migracion, await db.Database.GetAppliedMigrationsAsync());
            }

            async Task<string?> Padre(string slug) => await BaseDatosPrueba.EscalarAsync(cadena,
                $"SELECT p.slug FROM modulos m LEFT JOIN modulos p ON p.id = m.parent_id WHERE m.slug = '{slug}'") as string;

            Assert.Equal("rendicion-y-control", await Padre("nominas"));
            Assert.Equal("rendicion-y-control", await Padre("fonacide"));
            Assert.Equal("leyes-de-transparencia", await Padre("ley-5189-2014"));
            Assert.Equal("mi-carpeta", await Padre("ley-5282-2014"));
            Assert.Null(await Padre("noticias-y-actividades"));
            Assert.Null(await Padre("modulo-propio"));
            Assert.Equal(1L, await BaseDatosPrueba.EscalarAsync(cadena, "SELECT count(*) FROM modulos WHERE slug = 'leyes-de-transparencia'"));
            Assert.Equal(1L, await BaseDatosPrueba.EscalarAsync(cadena, "SELECT count(*) FROM modulos WHERE slug = 'rendicion-y-control'"));
            // Ausentes (ley-5282 no, contrataciones...) no se crean.
            Assert.Equal(0L, await BaseDatosPrueba.EscalarAsync(cadena, "SELECT count(*) FROM modulos WHERE slug = 'ordenanzas-y-presupuesto'"));
            Assert.Equal(2, await BaseDatosPrueba.EscalarAsync(cadena, "SELECT token_concurrencia FROM modulos WHERE slug = 'nominas'"));
            Assert.Equal(1, await BaseDatosPrueba.EscalarAsync(cadena, "SELECT token_concurrencia FROM modulos WHERE slug = 'ley-5282-2014'"));

            // Down: desagrupa y no borra modulos ajenos.
            await using (var db = Contexto(cadena))
            {
                await db.GetService<Microsoft.EntityFrameworkCore.Migrations.IMigrator>().MigrateAsync(Anterior);
            }

            Assert.Null(await Padre("nominas"));
            Assert.Equal("mi-carpeta", await Padre("ley-5282-2014"));
            Assert.Equal(1L, await BaseDatosPrueba.EscalarAsync(cadena, "SELECT count(*) FROM modulos WHERE slug = 'nominas'"));
            Assert.Equal(0L, await BaseDatosPrueba.EscalarAsync(cadena, "SELECT count(*) FROM modulos WHERE slug = 'rendicion-y-control'"));
            Assert.Equal(1L, await BaseDatosPrueba.EscalarAsync(cadena, "SELECT count(*) FROM modulos WHERE slug = 'leyes-de-transparencia'")); // preexistente, vacio de hijos pero no creado por la migracion: se borra solo si no tiene hijos
        }
        finally
        {
            BaseDatosPrueba.Eliminar(nombre);
        }
    }

    private static TransparenciaPuertoAdela.Persistence.PortalDbContext Contexto(string cadena) =>
        new(new DbContextOptionsBuilder<TransparenciaPuertoAdela.Persistence.PortalDbContext>().UseNpgsql(cadena).Options);
}
