using Microsoft.EntityFrameworkCore;
using Npgsql;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Domain.Comunes;
using TransparenciaPuertoAdela.Domain.Modulos;
using TransparenciaPuertoAdela.Domain.Publicaciones;

namespace TransparenciaPuertoAdela.IntegrationTests.Nucleo;

public class NucleoPersistenciaTests
{
    [Fact]
    public async Task La_migracion_crea_las_tablas_del_nucleo_y_la_busqueda_sin_acentos()
    {
        await using var bd = await NucleoBd.CrearAsync();
        foreach (var t in new[] { "modulos", "archivos", "publicaciones", "publicaciones_modulos", "publicaciones_archivos", "publicaciones_revisiones" })
        {
            Assert.True((bool)(await BaseDatosPrueba.EscalarAsync(bd.Cadena, $"SELECT to_regclass('public.{t}') IS NOT NULL"))!, t);
        }

        Assert.Equal("nomina funcionarios",
            await BaseDatosPrueba.EscalarAsync(bd.Cadena, "SELECT normalizar_busqueda('Nómina FUNCIONARIOS')"));
        // Sin columna de visibilidad en archivos.
        Assert.Equal(0L, await BaseDatosPrueba.EscalarAsync(bd.Cadena,
            "SELECT count(*) FROM information_schema.columns WHERE table_name='archivos' AND column_name='visibilidad'"));
    }

    [Fact]
    public async Task Las_revisiones_son_de_solo_insercion_en_la_base_de_datos()
    {
        await using var bd = await NucleoBd.CrearAsync();
        await using var u = bd.Nueva();
        var m = await NucleoBd.CrearModuloAsync(u);
        var a = await NucleoBd.CrearArchivoAsync(u);
        await NucleoBd.CrearFichaAsync(u, m, a);

        foreach (var sql in new[]
                 {
                     "UPDATE publicaciones_revisiones SET motivo = 'manipulado'",
                     "DELETE FROM publicaciones_revisiones",
                     "TRUNCATE publicaciones_revisiones",
                 })
        {
            var ex = await Assert.ThrowsAsync<PostgresException>(() => BaseDatosPrueba.EjecutarAsync(bd.Cadena, sql));
            Assert.Contains("solo insercion", ex.MessageText);
        }

        Assert.Equal(1L, await BaseDatosPrueba.EscalarAsync(bd.Cadena, "SELECT count(*) FROM publicaciones_revisiones"));
    }

    [Fact]
    public async Task Los_check_de_periodo_rechazan_numeros_fuera_de_rango_y_aceptan_nulos()
    {
        await using var bd = await NucleoBd.CrearAsync();
        await using var u = bd.Nueva();
        var m = await NucleoBd.CrearModuloAsync(u);
        var a = await NucleoBd.CrearArchivoAsync(u);
        var p = await NucleoBd.CrearFichaAsync(u, m, a);

        var ex = await Assert.ThrowsAsync<PostgresException>(() => BaseDatosPrueba.EjecutarAsync(bd.Cadena,
            $"UPDATE publicaciones SET numero_periodo = 13 WHERE id = '{p.Id}'"));
        Assert.Equal("23514", ex.SqlState);

        await BaseDatosPrueba.EjecutarAsync(bd.Cadena,
            $"UPDATE publicaciones SET numero_periodo = NULL, anio_periodo = NULL WHERE id = '{p.Id}'");
        await BaseDatosPrueba.EjecutarAsync(bd.Cadena,
            $"UPDATE publicaciones SET tipo_periodo = 'anual', numero_periodo = 99 WHERE id = '{p.Id}'");
    }

    [Fact]
    public async Task Mismo_sha256_crea_una_fila_por_carga_con_dueno_y_reutiliza_storage_key()
    {
        await using var bd = await NucleoBd.CrearAsync();
        await using var u = bd.Nueva();
        var primero = await NucleoBd.CrearArchivoAsync(u, "b", "clave-original", dueno: NucleoBd.Ana.Id);
        var existente = await u.Archivos.BuscarStorageKeyPorSha256Async(primero.Sha256);
        Assert.Equal("clave-original", existente);

        var segundo = await NucleoBd.CrearArchivoAsync(u, "b", existente!, dueno: NucleoBd.Beto.Id);
        Assert.NotEqual(primero.Id, segundo.Id);
        Assert.Equal(2L, await BaseDatosPrueba.EscalarAsync(bd.Cadena, $"SELECT count(*) FROM archivos WHERE sha256 = '{primero.Sha256}'"));
        Assert.Equal(1L, await BaseDatosPrueba.EscalarAsync(bd.Cadena, "SELECT count(DISTINCT storage_key) FROM archivos"));
        Assert.Equal(2L, await BaseDatosPrueba.EscalarAsync(bd.Cadena, "SELECT count(DISTINCT creado_por) FROM archivos"));
    }

    [Fact]
    public async Task El_flujo_completo_persiste_historial_y_el_mismo_usuario_puede_hacerlo_todo()
    {
        await using var bd = await NucleoBd.CrearAsync();
        await using var u = bd.Nueva();
        var m = await NucleoBd.CrearModuloAsync(u);
        var a = await NucleoBd.CrearArchivoAsync(u);
        var p = await NucleoBd.CrearFichaAsync(u, m, a);
        await NucleoBd.PublicarAsync(u, p);

        await using var lectura = bd.Nueva();
        var detalle = await lectura.Publicaciones.ObtenerDetalleAdminAsync(p.Id);
        Assert.Equal("published", detalle!.Estado);
        Assert.Equal(1, detalle.VersionPublicada);
        Assert.Equal(["creada", "enviada", "aprobada", "publicada"], detalle.Revisiones.Select(r => r.Evento).ToArray());
        Assert.All(detalle.Revisiones, r => Assert.Equal(NucleoBd.Ana.Id, r.ActorId));
        Assert.Single(detalle.Modulos);
        Assert.Single(detalle.Archivos);
    }

    [Fact]
    public async Task Dos_publicar_simultaneos_sobre_la_misma_version_uno_da_conflicto()
    {
        await using var bd = await NucleoBd.CrearAsync();
        await using var setup = bd.Nueva();
        var m = await NucleoBd.CrearModuloAsync(setup);
        var a = await NucleoBd.CrearArchivoAsync(setup);
        var p = await NucleoBd.CrearFichaAsync(setup, m, a);
        p.EnviarRevision(p.TokenConcurrencia, NucleoBd.Ana, NucleoBd.Ahora);
        await setup.Publicaciones.GuardarAsync(p, null);
        p.Aprobar(p.TokenConcurrencia, NucleoBd.Ana, NucleoBd.Ahora);
        await setup.Publicaciones.GuardarAsync(p, null);

        await using var u1 = bd.Nueva();
        await using var u2 = bd.Nueva();
        var p1 = (await u1.Publicaciones.ObtenerAsync(p.Id))!;
        var p2 = (await u2.Publicaciones.ObtenerAsync(p.Id))!;
        Assert.True(p1.Publicar(p1.TokenConcurrencia, NucleoBd.Ana, NucleoBd.Ahora).EsOk);
        Assert.True(p2.Publicar(p2.TokenConcurrencia, NucleoBd.Beto, NucleoBd.Ahora).EsOk);

        await u1.Publicaciones.GuardarAsync(p1, null);
        await Assert.ThrowsAsync<ConflictoConcurrenciaException>(() => u2.Publicaciones.GuardarAsync(p2, null));

        Assert.Equal(1L, await BaseDatosPrueba.EscalarAsync(bd.Cadena,
            $"SELECT count(*) FROM publicaciones_revisiones WHERE publicacion_id = '{p.Id}' AND evento = 'publicada'"));
    }

    [Fact]
    public async Task Dos_publicar_en_paralelo_con_la_misma_version_nunca_publican_dos_veces()
    {
        await using var bd = await NucleoBd.CrearAsync();
        await using var setup = bd.Nueva();
        var m = await NucleoBd.CrearModuloAsync(setup);
        var a = await NucleoBd.CrearArchivoAsync(setup);
        var p = await NucleoBd.CrearFichaAsync(setup, m, a);
        p.EnviarRevision(p.TokenConcurrencia, NucleoBd.Ana, NucleoBd.Ahora);
        await setup.Publicaciones.GuardarAsync(p, null);
        p.Aprobar(p.TokenConcurrencia, NucleoBd.Ana, NucleoBd.Ahora);
        await setup.Publicaciones.GuardarAsync(p, null);

        async Task<bool> Intentar()
        {
            await using var u = bd.Nueva();
            var f = (await u.Publicaciones.ObtenerAsync(p.Id))!;
            var r = f.Publicar(f.TokenConcurrencia, NucleoBd.Ana, NucleoBd.Ahora);
            if (!r.EsOk)
            {
                return false; // ya publicada por la otra: conflicto de estado
            }

            try
            {
                await u.Publicaciones.GuardarAsync(f, null);
                return true;
            }
            catch (ConflictoConcurrenciaException)
            {
                return false;
            }
        }

        var resultados = await Task.WhenAll(Intentar(), Intentar());
        Assert.Equal(1, resultados.Count(x => x));
    }

    [Fact]
    public async Task Corregir_una_publicada_no_cambia_lo_publico_hasta_publicar_la_nueva_version()
    {
        await using var bd = await NucleoBd.CrearAsync();
        await using var u = bd.Nueva();
        var m = await NucleoBd.CrearModuloAsync(u);
        var a = await NucleoBd.CrearArchivoAsync(u);
        var p = await NucleoBd.CrearFichaAsync(u, m, a, "Titulo original");
        await NucleoBd.PublicarAsync(u, p);

        Assert.True(p.NuevaVersion(p.TokenConcurrencia, NucleoBd.Ana, NucleoBd.Ahora).EsOk);
        await u.Publicaciones.GuardarAsync(p, null);
        Assert.True(p.Editar(NucleoBd.Ficha("Titulo CORREGIDO"), [m], [new AdjuntoPublicacion(a, 1, "Marzo")],
            p.TokenConcurrencia, NucleoBd.Ana, NucleoBd.Ahora).EsOk);
        await u.Publicaciones.GuardarAsync(p, null);

        await using var lectura = bd.Nueva();
        var publico = await lectura.Publicaciones.ObtenerPublicaAsync(p.SlugId);
        Assert.Equal("Titulo original", publico!.Titulo);
        Assert.Equal(1, publico.Version);
        Assert.Equal("publicada", publico.Estado);
        var admin = await lectura.Publicaciones.ObtenerDetalleAdminAsync(p.Id);
        Assert.Equal("Titulo CORREGIDO", admin!.Titulo);
        Assert.Equal(2, admin.VersionActual);
        Assert.Equal(1, admin.VersionPublicada);

        // Al publicar la version 2 lo publico cambia y la 1 queda como reemplazada con su snapshot.
        p.EnviarRevision(p.TokenConcurrencia, NucleoBd.Ana, NucleoBd.Ahora);
        await u.Publicaciones.GuardarAsync(p, null);
        p.Aprobar(p.TokenConcurrencia, NucleoBd.Ana, NucleoBd.Ahora);
        await u.Publicaciones.GuardarAsync(p, null);
        p.Publicar(p.TokenConcurrencia, NucleoBd.Ana, NucleoBd.Ahora);
        await u.Publicaciones.GuardarAsync(p, null);

        await using var despues = bd.Nueva();
        var nuevo = await despues.Publicaciones.ObtenerPublicaAsync(p.SlugId);
        Assert.Equal("Titulo CORREGIDO", nuevo!.Titulo);
        Assert.Equal(2, nuevo.Version);
        Assert.Equal([1, 2], nuevo.Historial.Select(h => h.Version).ToArray());
        var snapshotReemplazado = (string)(await BaseDatosPrueba.EscalarAsync(bd.Cadena,
            $"SELECT snapshot->>'titulo' FROM publicaciones_revisiones WHERE publicacion_id='{p.Id}' AND evento='reemplazada'"))!;
        Assert.Equal("Titulo original", snapshotReemplazado);
    }

    [Fact]
    public async Task La_busqueda_publica_ignora_acentos_y_mayusculas_y_filtra()
    {
        await using var bd = await NucleoBd.CrearAsync();
        await using var u = bd.Nueva();
        var m = await NucleoBd.CrearModuloAsync(u, "Nominas", "nominas");
        var otro = await NucleoBd.CrearModuloAsync(u, "Otros", "otros");
        var a1 = await NucleoBd.CrearArchivoAsync(u, "c", "k1");
        var a2 = await NucleoBd.CrearArchivoAsync(u, "d", "k2");
        var p1 = await NucleoBd.CrearFichaAsync(u, m, a1, "Nómina de Funcionarios");
        await NucleoBd.PublicarAsync(u, p1);
        var p2 = Publicacion.Crear(NucleoBd.Ficha("Resolución 100%", "Texto con guion_bajo"), [otro],
            [new AdjuntoPublicacion(a2, 1, null)], NucleoBd.Ana, NucleoBd.Ahora).Valor!;
        await u.Publicaciones.AgregarAsync(p2, null);
        await NucleoBd.PublicarAsync(u, p2);
        // Una tercera sin publicar no aparece.
        var a3 = await NucleoBd.CrearArchivoAsync(u, "e", "k3");
        await NucleoBd.CrearFichaAsync(u, m, a3, "Borrador nomina secreta");

        await using var r = bd.Nueva();
        var q1 = await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(Q: "NOMINA"));
        Assert.Equal(1, q1.Total);
        Assert.Equal("Nómina de Funcionarios", q1.Items[0].Titulo);

        var conAcento = await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(Q: "resolución"));
        Assert.Equal(1, conAcento.Total);
        // % y _ en la busqueda son texto literal, no comodines.
        Assert.Equal(1, (await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(Q: "100%"))).Total);
        Assert.Equal(1, (await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(Q: "%"))).Total);
        Assert.Equal(1, (await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(Q: "guion_bajo"))).Total);
        Assert.Equal(0, (await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(Q: "guionXbajo"))).Total);

        Assert.Equal(1, (await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(ModuloSlug: "nominas"))).Total);
        Assert.Equal(2, (await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(AnioPeriodo: 2026, NumeroPeriodo: 3))).Total);
        Assert.Equal(0, (await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas(AnioPeriodo: 2025))).Total);
        Assert.Equal(2, (await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas())).Total);
    }

    [Fact]
    public async Task Ficha_archivada_nunca_publicada_es_404_y_publicada_es_retirada_sin_archivos_ni_descarga()
    {
        await using var bd = await NucleoBd.CrearAsync();
        await using var u = bd.Nueva();
        var m = await NucleoBd.CrearModuloAsync(u);
        var a1 = await NucleoBd.CrearArchivoAsync(u, "f", "k1");
        var a2 = await NucleoBd.CrearArchivoAsync(u, "g", "k2");
        var nunca = await NucleoBd.CrearFichaAsync(u, m, a1, "Nunca publicada");
        var publicada = await NucleoBd.CrearFichaAsync(u, m, a2, "Estuvo publicada");
        await NucleoBd.PublicarAsync(u, publicada);

        // Antes de retirar: archivo publico y descargable.
        Assert.True(await u.Archivos.EsPublicoAsync(a2.Id));
        Assert.NotNull(await u.Publicaciones.ObtenerArchivoPublicoAsync(publicada.Id, a2.Id));
        Assert.False(await u.Archivos.EsPublicoAsync(a1.Id));

        Assert.True(nunca.Archivar(nunca.TokenConcurrencia, NucleoBd.Ana, NucleoBd.Ahora).EsOk);
        await u.Publicaciones.GuardarAsync(nunca, null);
        Assert.True(publicada.Archivar(publicada.TokenConcurrencia, NucleoBd.Ana, NucleoBd.Ahora).EsOk);
        await u.Publicaciones.GuardarAsync(publicada, null);

        await using var r = bd.Nueva();
        Assert.Null(await r.Publicaciones.ObtenerPublicaAsync(nunca.SlugId));
        var retirada = await r.Publicaciones.ObtenerPublicaAsync(publicada.Id.ToString());
        Assert.Equal("retirada", retirada!.Estado);
        Assert.Empty(retirada.Archivos);
        Assert.Null(await r.Publicaciones.ObtenerArchivoPublicoAsync(publicada.Id, a2.Id));
        Assert.False(await r.Archivos.EsPublicoAsync(a2.Id));
        Assert.Equal(0, (await r.Publicaciones.BuscarPublicasAsync(new FiltroPublicacionesPublicas())).Total);
        // El historial interno conserva todo (nada se borra).
        Assert.Contains("archivada", (await r.Publicaciones.ObtenerDetalleAdminAsync(publicada.Id))!.Revisiones.Select(x => x.Evento));
    }

    [Fact]
    public async Task Descarga_publica_de_archivo_de_otra_ficha_o_no_publicado_es_nula()
    {
        await using var bd = await NucleoBd.CrearAsync();
        await using var u = bd.Nueva();
        var m = await NucleoBd.CrearModuloAsync(u);
        var a1 = await NucleoBd.CrearArchivoAsync(u, "h", "k1");
        var a2 = await NucleoBd.CrearArchivoAsync(u, "i", "k2");
        var p1 = await NucleoBd.CrearFichaAsync(u, m, a1, "Ficha uno");
        var p2 = await NucleoBd.CrearFichaAsync(u, m, a2, "Ficha dos");
        await NucleoBd.PublicarAsync(u, p1);
        await NucleoBd.PublicarAsync(u, p2);

        Assert.NotNull(await u.Publicaciones.ObtenerArchivoPublicoAsync(p1.Id, a1.Id));
        Assert.Null(await u.Publicaciones.ObtenerArchivoPublicoAsync(p1.Id, a2.Id));
        Assert.True(await u.Publicaciones.ArchivoPerteneceAFichaAsync(p1.Id, a1.Id));
        Assert.False(await u.Publicaciones.ArchivoPerteneceAFichaAsync(p1.Id, a2.Id));
    }

    [Fact]
    public async Task Modulo_con_token_viejo_o_slug_repetido_da_conflicto()
    {
        await using var bd = await NucleoBd.CrearAsync();
        await using var setup = bd.Nueva();
        var m = await NucleoBd.CrearModuloAsync(setup, "Uno", "uno");

        await using var u1 = bd.Nueva();
        await using var u2 = bd.Nueva();
        var m1 = (await u1.Modulos.ObtenerAsync(m.Id))!;
        var m2 = (await u2.Modulos.ObtenerAsync(m.Id))!;
        Assert.True(m1.Actualizar(null, "uno", "Uno editado", null, 1, true, m1.TokenConcurrencia, false).EsOk);
        Assert.True(m2.Actualizar(null, "uno", "Uno otra edicion", null, 1, true, m2.TokenConcurrencia, false).EsOk);
        await u1.Modulos.GuardarAsync(m1, null);
        await Assert.ThrowsAsync<ConflictoConcurrenciaException>(() => u2.Modulos.GuardarAsync(m2, null));

        await using var u3 = bd.Nueva();
        var duplicado = Modulo.Crear(null, "uno", "Otro", null, 1, true, NucleoBd.Ana.Id, NucleoBd.Ahora).Valor!;
        await Assert.ThrowsAsync<ConflictoConcurrenciaException>(() => u3.Modulos.AgregarAsync(duplicado, null));
    }

    [Fact]
    public async Task Modulos_publicos_son_solo_activos_y_visibles_y_el_mapa_de_padres_detecta_ciclos()
    {
        await using var bd = await NucleoBd.CrearAsync();
        await using var u = bd.Nueva();
        var raiz = await NucleoBd.CrearModuloAsync(u, "Raiz", "raiz");
        var oculto = await NucleoBd.CrearModuloAsync(u, "Oculto", "oculto", visible: false);
        var archivado = await NucleoBd.CrearModuloAsync(u, "Archivado", "archivado");
        archivado.Archivar(archivado.TokenConcurrencia, NucleoBd.Ana.Id, NucleoBd.Ahora, "prueba");
        await u.Modulos.GuardarAsync(archivado, null);
        var hijo = Modulo.Crear(raiz.Id, "hijo", "Hijo", null, 2, true, NucleoBd.Ana.Id, NucleoBd.Ahora).Valor!;
        await u.Modulos.AgregarAsync(hijo, null);

        // La migracion GruposDeModulos deja 3 grupos publicos en toda base nueva; se descuentan aqui.
        string[] grupos = ["leyes-de-transparencia", "rendicion-y-control", "normativa-y-documentos"];
        Assert.Equal(["raiz", "hijo"],
            (await u.Modulos.ListarPublicosAsync()).Select(x => x.Slug).Where(x => !grupos.Contains(x)).ToArray());
        Assert.Null(await u.Modulos.ObtenerPublicoPorSlugAsync("oculto"));
        Assert.Equal(3 + grupos.Length, (await u.Modulos.ListarAsync(false)).Count);
        Assert.Equal(4 + grupos.Length, (await u.Modulos.ListarAsync(true)).Count);
        Assert.True(await u.Modulos.ExisteSlugAsync("raiz", null));
        Assert.False(await u.Modulos.ExisteSlugAsync("raiz", raiz.Id));

        var padres = await u.Modulos.ObtenerMapaPadresAsync();
        Assert.True(CiclosModulos.CreariaCiclo(raiz.Id, hijo.Id, padres));
        Assert.False(CiclosModulos.CreariaCiclo(hijo.Id, null, padres));
        _ = oculto;
    }

    [Fact]
    public async Task Cambio_y_auditoria_van_en_la_misma_transaccion_y_se_revierten_juntos()
    {
        await using var bd = await NucleoBd.CrearAsync();
        await using var u = bd.Nueva();
        var m = await NucleoBd.CrearModuloAsync(u);
        var a = await NucleoBd.CrearArchivoAsync(u);

        // Auditoria invalida (accion > 100 caracteres): la BD la rechaza y la ficha no debe quedar guardada.
        var p = Publicacion.Crear(NucleoBd.Ficha(), [m], [new AdjuntoPublicacion(a, 1, null)], NucleoBd.Ana, NucleoBd.Ahora).Valor!;
        var mala = new AuditoriaEvento { Accion = new string('x', 150), Resultado = ResultadoAuditoria.Ok };
        await Assert.ThrowsAsync<DbUpdateException>(() => u.Publicaciones.AgregarAsync(p, mala));
        Assert.Equal(0L, await BaseDatosPrueba.EscalarAsync(bd.Cadena, "SELECT count(*) FROM publicaciones"));
        Assert.Equal(0L, await BaseDatosPrueba.EscalarAsync(bd.Cadena, "SELECT count(*) FROM publicaciones_revisiones"));

        // Caso bueno: ficha, revision y auditoria quedan juntas.
        await using var u2 = bd.Nueva();
        var m2 = (await u2.Modulos.ObtenerAsync(m.Id))!;
        var a2 = (await u2.Archivos.ObtenerAsync(a.Id))!;
        var p2 = Publicacion.Crear(NucleoBd.Ficha(), [m2], [new AdjuntoPublicacion(a2, 1, null)], NucleoBd.Ana, NucleoBd.Ahora).Valor!;
        await u2.Publicaciones.AgregarAsync(p2, new AuditoriaEvento
        {
            Accion = AccionesAuditoria.PublicacionCreada, Resultado = ResultadoAuditoria.Ok,
            Entidad = "publicaciones", EntidadId = p2.Id.ToString(), ActorId = NucleoBd.Ana.Id,
        });
        Assert.Equal(1L, await BaseDatosPrueba.EscalarAsync(bd.Cadena, "SELECT count(*) FROM publicaciones"));
        Assert.Equal(1L, await BaseDatosPrueba.EscalarAsync(bd.Cadena, "SELECT count(*) FROM publicaciones_revisiones"));
        Assert.Equal(1L, await BaseDatosPrueba.EscalarAsync(bd.Cadena,
            $"SELECT count(*) FROM auditoria_eventos WHERE accion = '{AccionesAuditoria.PublicacionCreada}'"));
    }

    [Fact]
    public async Task El_dbcontext_rechaza_modificar_revisiones_aunque_la_bd_no_lo_hiciera()
    {
        await using var bd = await NucleoBd.CrearAsync();
        await using var u = bd.Nueva();
        var m = await NucleoBd.CrearModuloAsync(u);
        var a = await NucleoBd.CrearArchivoAsync(u);
        var p = await NucleoBd.CrearFichaAsync(u, m, a);

        var rev = await u.Db.PublicacionesRevisiones.FirstAsync(r => r.PublicacionId == p.Id);
        rev.Motivo = "cambiado";
        await Assert.ThrowsAsync<InvalidOperationException>(() => u.Db.SaveChangesAsync());
    }

    [Fact]
    public async Task Listado_admin_filtra_por_estado_dueno_y_texto_sin_acentos()
    {
        await using var bd = await NucleoBd.CrearAsync();
        await using var u = bd.Nueva();
        var m = await NucleoBd.CrearModuloAsync(u);
        var a1 = await NucleoBd.CrearArchivoAsync(u, "j", "k1");
        var a2 = await NucleoBd.CrearArchivoAsync(u, "k", "k2");
        await NucleoBd.CrearFichaAsync(u, m, a1, "Nómina Ana", NucleoBd.Ana);
        var deBeto = await NucleoBd.CrearFichaAsync(u, m, a2, "Otra de Beto", NucleoBd.Beto);
        deBeto.EnviarRevision(deBeto.TokenConcurrencia, NucleoBd.Beto, NucleoBd.Ahora);
        await u.Publicaciones.GuardarAsync(deBeto, null);

        Assert.Equal(2, (await u.Publicaciones.ListarAdminAsync(new FiltroPublicacionesAdmin())).Total);
        Assert.Equal(1, (await u.Publicaciones.ListarAdminAsync(new FiltroPublicacionesAdmin(Estado: "in_review"))).Total);
        Assert.Equal(1, (await u.Publicaciones.ListarAdminAsync(new FiltroPublicacionesAdmin(SoloCreadoPor: NucleoBd.Ana.Id))).Total);
        Assert.Equal(1, (await u.Publicaciones.ListarAdminAsync(new FiltroPublicacionesAdmin(Q: "nomina"))).Total);
        Assert.Equal(2, (await u.Publicaciones.ListarAdminAsync(new FiltroPublicacionesAdmin(ModuloId: m.Id))).Total);
        Assert.Equal(0, (await u.Publicaciones.ListarAdminAsync(new FiltroPublicacionesAdmin(Estado: "published"))).Total);
    }
}
