using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TransparenciaPuertoAdela.IntegrationTests.Nucleo;
using TransparenciaPuertoAdela.Persistence;
using TransparenciaPuertoAdela.Persistence.Migracion;
using TransparenciaPuertoAdela.Persistence.Siembra;

namespace TransparenciaPuertoAdela.IntegrationTests.Contenidos;

/// <summary>Siembra idempotente de contenidos y migracion ContenidosInstitucionales (base vacia y base con datos previos).</summary>
public class SiembraYMigracionContenidosTests
{
    private const string Migracion = "20261216200000_ContenidosInstitucionales";
    private const string Anterior = "20261216190000_PublicacionesOrdenPeriodo";

    [Fact]
    public async Task El_modelo_y_las_migraciones_coinciden_y_la_migracion_se_aplica_en_base_vacia()
    {
        await using var bd = await NucleoBd.CrearAsync();
        await using var db = bd.NuevoContexto();
        Assert.False(db.Database.HasPendingModelChanges());
        Assert.Contains(Migracion, db.Database.GetMigrations());
        Assert.Contains(Migracion, await db.Database.GetAppliedMigrationsAsync());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        Assert.Equal(0, await db.ContenidosInstitucionales.CountAsync());
    }

    [Fact]
    public async Task La_migracion_solo_crea_la_tabla_y_no_altera_los_datos_existentes()
    {
        var cadena = BaseDatosPrueba.Crear(out var nombre);
        try
        {
            await using (var previo = new PortalDbContext(new DbContextOptionsBuilder<PortalDbContext>().UseNpgsql(cadena).Options))
            {
                await previo.GetService<IMigrator>().MigrateAsync(Anterior);
                Assert.DoesNotContain(Migracion, await previo.Database.GetAppliedMigrationsAsync());
            }

            Assert.Equal(DBNull.Value, await BaseDatosPrueba.EscalarAsync(cadena, "SELECT to_regclass('contenidos_institucionales')::text"));
            var modulo = Guid.NewGuid();
            await BaseDatosPrueba.EjecutarAsync(cadena,
                "INSERT INTO modulos (id, slug, nombre, orden, visible, activo, token_concurrencia, creado_en_utc, creado_por) " +
                $"VALUES ('{modulo}', 'previo', 'Previo', 1, true, true, 1, now(), '{Guid.NewGuid()}')");

            await using (var db = new PortalDbContext(new DbContextOptionsBuilder<PortalDbContext>().UseNpgsql(cadena).Options))
            {
                await db.AplicarMigracionesAsync();
                Assert.Contains(Migracion, await db.Database.GetAppliedMigrationsAsync());
            }

            // Esta migracion no toca modulos; los 3 grupos nuevos los crea GruposDeModulos, que se aplica despues en el mismo arranque.
            Assert.Equal(1L, await BaseDatosPrueba.EscalarAsync(cadena, "SELECT count(*) FROM modulos WHERE slug NOT IN ('rendicion-y-control', 'leyes-de-transparencia', 'normativa-y-documentos')"));
            Assert.Equal("Previo", await BaseDatosPrueba.EscalarAsync(cadena, $"SELECT nombre FROM modulos WHERE id = '{modulo}'"));
            Assert.Equal(0L, await BaseDatosPrueba.EscalarAsync(cadena, "SELECT count(*) FROM contenidos_institucionales"));
        }
        finally
        {
            BaseDatosPrueba.Eliminar(nombre);
        }
    }

    [Fact]
    public async Task La_siembra_es_idempotente_y_no_pisa_ediciones_ni_repone_lo_oculto()
    {
        await using var bd = await NucleoBd.CrearAsync();
        var reloj = TimeProvider.System;

        await using (var db = bd.NuevoContexto())
        {
            await SembradorContenidos.EjecutarAsync(db, reloj);
            await SembradorContenidos.EjecutarAsync(db, reloj);
            Assert.Equal(14, await db.ContenidosInstitucionales.CountAsync());
            Assert.Equal(14, await db.ContenidosInstitucionales.Select(c => c.Clave).Distinct().CountAsync());
        }

        await using (var db = bd.NuevoContexto())
        {
            var patente = await db.ContenidosInstitucionales.SingleAsync(c => c.Clave == "servicio-patente-comercial");
            Assert.True(patente.Actualizar(patente.Categoria, "Patente editada", "Texto editado por el panel.", null, false, 9, true,
                patente.TokenConcurrencia, Guid.NewGuid(), DateTimeOffset.UtcNow).EsOk);
            var dir = await db.ContenidosInstitucionales.SingleAsync(c => c.Clave == "contacto-direccion");
            Assert.True(dir.CambiarVisibilidad(false, dir.TokenConcurrencia, Guid.NewGuid(), DateTimeOffset.UtcNow).EsOk);
            await db.SaveChangesAsync();
        }

        await using (var db = bd.NuevoContexto())
        {
            await SembradorContenidos.EjecutarAsync(db, reloj);
        }

        await using (var db = bd.NuevoContexto())
        {
            Assert.Equal(14, await db.ContenidosInstitucionales.CountAsync());
            var patente = await db.ContenidosInstitucionales.SingleAsync(c => c.Clave == "servicio-patente-comercial");
            Assert.Equal("Patente editada", patente.Titulo);
            Assert.Equal("Texto editado por el panel.", patente.Texto);
            Assert.False(patente.PendienteConfirmacion);
            Assert.False((await db.ContenidosInstitucionales.SingleAsync(c => c.Clave == "contacto-direccion")).Visible);
        }
    }

    [Fact]
    public async Task La_siembra_trae_los_textos_neutrales_acordados()
    {
        await using var bd = await NucleoBd.CrearAsync();
        await using var db = bd.NuevoContexto();
        await SembradorContenidos.EjecutarAsync(db, TimeProvider.System);
        var todos = await db.ContenidosInstitucionales.AsNoTracking().ToListAsync();

        Assert.All(todos.Where(c => c.Grupo == "servicio" && c.Clave != "servicio-documentos-municipales"), c => Assert.True(c.PendienteConfirmacion));
        Assert.All(todos.Where(c => c.Grupo == "autoridad"), c => Assert.True(c.PendienteConfirmacion));
        Assert.All(todos.Where(c => c.Grupo == "contacto"), c => Assert.True(c.PendienteConfirmacion && c.Texto.Length == 0));
        Assert.Equal(["Dirección", "Correo", "Teléfono", "Horario"],
            todos.Where(c => c.Grupo == "contacto").OrderBy(c => c.Orden).Select(c => c.Titulo).ToArray());
        Assert.Equal(["Intendencia Municipal", "Junta Municipal"],
            todos.Where(c => c.Grupo == "autoridad").OrderBy(c => c.Orden).Select(c => c.Titulo).ToArray());
        Assert.All(todos, c => Assert.True(c.Visible));
        // Los enlaces sembrados cumplen la misma regla que el panel.
        Assert.All(todos, c => Assert.True(TransparenciaPuertoAdela.Domain.Contenidos.ContenidoInstitucional.EnlaceValido(c.Enlace)));
    }
}
