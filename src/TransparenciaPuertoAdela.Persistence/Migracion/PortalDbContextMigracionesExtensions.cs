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
    public static async Task AplicarMigracionesAsync(this PortalDbContext db, CancellationToken ct = default)
    {
        await db.Database.OpenConnectionAsync(ct);
        try
        {
            await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_lock({ClaveAdvisoryLock})", ct);
            try
            {
                await db.Database.MigrateAsync(ct);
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
