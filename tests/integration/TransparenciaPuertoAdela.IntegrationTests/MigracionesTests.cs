using Microsoft.EntityFrameworkCore;
using Npgsql;
using TransparenciaPuertoAdela.Persistence;
using TransparenciaPuertoAdela.Persistence.Migracion;

namespace TransparenciaPuertoAdela.IntegrationTests;

public class MigracionesTests
{
    [Fact]
    public async Task Arranque_aplica_migracion_inicial_y_crea_tablas_de_identidad_y_auditoria()
    {
        using var fabrica = new PortalFactory();
        using var _ = fabrica.CreateClient();

        foreach (var tabla in new[] { "usuarios", "roles", "usuarios_roles", "auditoria_eventos", "claves_proteccion_datos" })
        {
            var existe = await BaseDatosPrueba.EscalarAsync(fabrica.CadenaConexion, $"SELECT to_regclass('public.{tabla}') IS NOT NULL");
            Assert.True((bool)existe!, $"Falta la tabla {tabla}");
        }

        var migraciones = await BaseDatosPrueba.EscalarAsync(fabrica.CadenaConexion,
            "SELECT count(*) FROM \"__EFMigrationsHistory\" WHERE \"MigrationId\" LIKE '%_Inicial'");
        Assert.Equal(1L, migraciones);
    }

    [Fact]
    public async Task Varios_arranques_concurrentes_de_migracion_no_fallan()
    {
        var cadena = BaseDatosPrueba.Crear(out var nombre);
        try
        {
            var tareas = Enumerable.Range(0, 5).Select(_ => Task.Run(async () =>
            {
                var opciones = new DbContextOptionsBuilder<PortalDbContext>().UseNpgsql(cadena).Options;
                await using var db = new PortalDbContext(opciones);
                await db.AplicarMigracionesAsync();
            })).ToArray();

            await Task.WhenAll(tareas);

            var n = await BaseDatosPrueba.EscalarAsync(cadena, "SELECT count(*) FROM \"__EFMigrationsHistory\"");
            await using var contexto = new PortalDbContext(new DbContextOptionsBuilder<PortalDbContext>().UseNpgsql(cadena).Options);
            Assert.Equal((long)contexto.Database.GetMigrations().Count(), n);
        }
        finally
        {
            BaseDatosPrueba.Eliminar(nombre);
        }
    }

    [Fact]
    public async Task Dos_instancias_de_la_api_arrancando_a_la_vez_sobre_la_misma_bd_no_fallan_y_siembran_un_solo_superadmin()
    {
        BaseDatosPrueba.Crear(out var nombre);
        try
        {
            using var f1 = PortalFactory.Con(nombre, 1000);
            using var f2 = PortalFactory.Con(nombre, 1000);
            await Task.WhenAll(
                Task.Run(() => f1.CreateClient()),
                Task.Run(() => f2.CreateClient()));

            var admins = await BaseDatosPrueba.EscalarAsync(f1.CadenaConexion, "SELECT count(*) FROM usuarios");
            Assert.Equal(1L, admins);
            var roles = await BaseDatosPrueba.EscalarAsync(f1.CadenaConexion, "SELECT count(*) FROM roles");
            Assert.Equal(5L, roles);
        }
        finally
        {
            BaseDatosPrueba.Eliminar(nombre);
        }
    }

    [Fact]
    public async Task Auditoria_es_de_solo_insercion_en_la_base_de_datos()
    {
        using var fabrica = new PortalFactory();
        using var cliente = new ClienteApi(fabrica);
        await cliente.LoginAsync("nadie@test.local", "x" + new string('y', 12)); // genera un evento
        var cadena = fabrica.CadenaConexion;

        foreach (var sql in new[]
                 {
                     "UPDATE auditoria_eventos SET accion = 'manipulada'",
                     "DELETE FROM auditoria_eventos",
                     "TRUNCATE auditoria_eventos",
                 })
        {
            var ex = await Assert.ThrowsAsync<PostgresException>(() => BaseDatosPrueba.EjecutarAsync(cadena, sql));
            Assert.Contains("solo insercion", ex.MessageText);
        }

        var n = (long)(await BaseDatosPrueba.EscalarAsync(cadena, "SELECT count(*) FROM auditoria_eventos"))!;
        Assert.True(n >= 1);
    }
}
