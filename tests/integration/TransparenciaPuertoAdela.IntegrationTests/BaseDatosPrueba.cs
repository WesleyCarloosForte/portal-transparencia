using Npgsql;

namespace TransparenciaPuertoAdela.IntegrationTests;

/// <summary>Bases de datos efimeras en un PostgreSQL REAL (TEST_POSTGRES apunta a la BD de mantenimiento).</summary>
public static class BaseDatosPrueba
{
    private static string Admin =>
        Environment.GetEnvironmentVariable("TEST_POSTGRES")
        ?? throw new InvalidOperationException(
            "Defina TEST_POSTGRES con la cadena de conexion a un PostgreSQL real (ver docs/API_FASE2.md).");

    public static string Crear(out string nombre)
    {
        nombre = "portal_test_" + Guid.NewGuid().ToString("N");
        using var cn = new NpgsqlConnection(Admin);
        cn.Open();
        using var cmd = new NpgsqlCommand($"CREATE DATABASE \"{nombre}\"", cn);
        cmd.ExecuteNonQuery();
        return ConCadena(nombre);
    }

    public static string ConCadena(string nombre) =>
        new NpgsqlConnectionStringBuilder(Admin) { Database = nombre, Pooling = true, MaxPoolSize = 20 }.ConnectionString;

    public static void Eliminar(string nombre)
    {
        NpgsqlConnection.ClearAllPools();
        using var cn = new NpgsqlConnection(Admin);
        cn.Open();
        using var cmd = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{nombre}\" WITH (FORCE)", cn);
        cmd.ExecuteNonQuery();
    }

    public static async Task<object?> EscalarAsync(string cadena, string sql)
    {
        await using var cn = new NpgsqlConnection(cadena);
        await cn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, cn);
        return await cmd.ExecuteScalarAsync();
    }

    public static async Task<int> EjecutarAsync(string cadena, string sql)
    {
        await using var cn = new NpgsqlConnection(cadena);
        await cn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, cn);
        return await cmd.ExecuteNonQueryAsync();
    }
}
