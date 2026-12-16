using Microsoft.EntityFrameworkCore;

namespace TransparenciaPuertoAdela.Persistence.Migracion;

public static class PortalDbContextMigracionesExtensions
{
    /// <summary>Clave del advisory lock que serializa migraciones entre instancias.</summary>
    public const long ClaveAdvisoryLock = 7_410_226_001L;

    /// <summary>
    /// Aplica las migraciones EF Core pendientes serializadas con pg_advisory_lock
    /// (varias instancias pueden arrancar a la vez sin fallar).
    /// </summary>
    public static Task AplicarMigracionesAsync(this PortalDbContext db, CancellationToken ct = default) =>
        db.EjecutarBajoAdvisoryLockAsync(() => db.Database.MigrateAsync(ct), ct);

    /// <summary>
    /// Ejecuta <paramref name="accion"/> manteniendo el mismo pg_advisory_lock que las migraciones.
    /// Lo usa tambien la siembra inicial: sin el lock, dos instancias que arrancan a la vez pasan ambas la
    /// comprobacion "no existe" y una choca con la restriccion unica (23505).
    /// El lock es de sesion sobre la conexion de este contexto; la accion puede usar otros contextos.
    /// </summary>
    public static async Task EjecutarBajoAdvisoryLockAsync(
        this PortalDbContext db, Func<Task> accion, CancellationToken ct = default)
    {
        await db.Database.OpenConnectionAsync(ct);
        try
        {
            await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_lock({ClaveAdvisoryLock})", ct);
            try
            {
                await accion();
            }
            finally
            {
                await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_unlock({ClaveAdvisoryLock})", CancellationToken.None);
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
}
