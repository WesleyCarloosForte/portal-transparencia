using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TransparenciaPuertoAdela.Persistence.Migracion;

namespace TransparenciaPuertoAdela.IntegrationTests.Nucleo;

/// <summary>La migracion PublicacionesOrdenPeriodo coincide con el modelo, se descubre y se aplica en base vacia y sobre datos previos.</summary>
public class MigracionOrdenPeriodoTests
{
    private const string Migracion = "20261216190000_PublicacionesOrdenPeriodo";
    private const string Anterior = "20261216180000_ArchivosPptxMp4Svg";

    [Fact]
    public async Task El_modelo_y_las_migraciones_coinciden_y_la_migracion_se_aplica_en_base_vacia()
    {
        await using var bd = await NucleoBd.CrearAsync();
        await using var db = bd.NuevoContexto();
        Assert.False(db.Database.HasPendingModelChanges());
        Assert.Contains(Migracion, db.Database.GetMigrations());
        Assert.Contains(Migracion, await db.Database.GetAppliedMigrationsAsync());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
    }

    [Fact]
    public async Task La_migracion_se_aplica_sobre_publicaciones_existentes_y_calcula_las_columnas()
    {
        var cadena = BaseDatosPrueba.Crear(out var nombre);
        try
        {
            await using (var previo = new TransparenciaPuertoAdela.Persistence.PortalDbContext(
                new DbContextOptionsBuilder<TransparenciaPuertoAdela.Persistence.PortalDbContext>().UseNpgsql(cadena).Options))
            {
                await previo.GetService<IMigrator>().MigrateAsync(Anterior);
                Assert.DoesNotContain(Migracion, await previo.Database.GetAppliedMigrationsAsync());
            }

            var id = Guid.NewGuid();
            var autor = Guid.NewGuid();
            await BaseDatosPrueba.EjecutarAsync(cadena,
                "INSERT INTO publicaciones (id, slug_id, titulo, estado, version_actual, version_publicada, creado_por, creado_en_utc, " +
                $"actualizado_en_utc, token_concurrencia, activo, publicado_en_utc) VALUES ('{id}', 'previa-1', 'Previa', 'published', 1, 1, " +
                $"'{autor}', now(), now(), 1, true, now())");
            await BaseDatosPrueba.EjecutarAsync(cadena,
                "INSERT INTO publicaciones_revisiones (publicacion_id, version, evento, estado_nuevo, instante_utc, snapshot, modulos_slugs) " +
                $"VALUES ('{id}', 1, 'publicada', 'published', now(), '{{\"titulo\":\"Previa\",\"tipoPeriodo\":\"trimestral\",\"fechaDocumento\":\"2026-03-09\"}}', '{{}}'), " +
                $"('{id}', 2, 'publicada', 'published', now(), '{{\"titulo\":\"Sin datos\",\"tipoPeriodo\":null,\"fechaDocumento\":null}}', '{{}}')");

            await using (var db = new TransparenciaPuertoAdela.Persistence.PortalDbContext(
                new DbContextOptionsBuilder<TransparenciaPuertoAdela.Persistence.PortalDbContext>().UseNpgsql(cadena).Options))
            {
                await db.AplicarMigracionesAsync();
                Assert.Contains(Migracion, await db.Database.GetAppliedMigrationsAsync());
            }

            Assert.Equal("trimestral", await BaseDatosPrueba.EscalarAsync(cadena,
                "SELECT tipo_periodo FROM publicaciones_revisiones WHERE version = 1"));
            Assert.Equal(20260309, await BaseDatosPrueba.EscalarAsync(cadena,
                "SELECT fecha_documento_num FROM publicaciones_revisiones WHERE version = 1"));
            Assert.Equal(DBNull.Value, await BaseDatosPrueba.EscalarAsync(cadena,
                "SELECT tipo_periodo FROM publicaciones_revisiones WHERE version = 2"));
            Assert.Equal(DBNull.Value, await BaseDatosPrueba.EscalarAsync(cadena,
                "SELECT fecha_documento_num FROM publicaciones_revisiones WHERE version = 2"));
            Assert.Equal(2L, await BaseDatosPrueba.EscalarAsync(cadena, "SELECT count(*) FROM publicaciones_revisiones"));
        }
        finally
        {
            BaseDatosPrueba.Eliminar(nombre);
        }
    }
}
