using Microsoft.EntityFrameworkCore;
using TransparenciaPuertoAdela.Domain.Modulos;
using TransparenciaPuertoAdela.Persistence.Migracion;

namespace TransparenciaPuertoAdela.Persistence.Siembra;

/// <summary>
/// Siembra idempotente de un unico modulo "Nominas" (slug <c>nominas</c>) para que /nominas exista. Los demas se crean
/// desde el panel. Si ya hay un modulo con ese slug (aunque este archivado u oculto) no hace nada.
/// </summary>
public static class SembradorModulos
{
    public const string SlugNominas = "nominas";

    /// <summary>Actor de sistema de la siembra (no es un usuario).</summary>
    public static readonly Guid ActorSistema = Guid.Empty;

    public static async Task EjecutarAsync(PortalDbContext db, TimeProvider reloj, CancellationToken ct = default)
    {
        await db.EjecutarBajoAdvisoryLockAsync(async () =>
        {
            if (await db.Modulos.AnyAsync(m => m.Slug == SlugNominas, ct))
            {
                return;
            }

            var m = Modulo.Crear(null, SlugNominas, "Nóminas", "Nóminas de personal publicadas por la institución.", 1,
                visible: true, ActorSistema, reloj.GetUtcNow()).Valor!;
            db.Modulos.Add(m);
            await db.SaveChangesAsync(ct);
        }, ct);
    }
}
