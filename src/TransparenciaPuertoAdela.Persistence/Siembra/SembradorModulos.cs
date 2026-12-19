using Microsoft.EntityFrameworkCore;
using TransparenciaPuertoAdela.Domain.Modulos;
using TransparenciaPuertoAdela.Persistence.Migracion;

namespace TransparenciaPuertoAdela.Persistence.Siembra;

/// <summary>
/// Siembra idempotente de un unico modulo "Nominas" (slug <c>nominas</c>) para que /nominas exista. Los demas se crean
/// desde el panel. Si ya hay un modulo con ese slug (aunque este archivado u oculto) no hace nada, asi que nunca pisa
/// cambios posteriores del administrador. Al crearlo lo ubica bajo el grupo <c>rendicion-y-control</c> si existe y esta
/// activo (la migracion GruposDeModulos crea el grupo antes de que corra este sembrador).
/// </summary>
public static class SembradorModulos
{
    public const string SlugNominas = "nominas";
    public const string SlugGrupoNominas = "rendicion-y-control";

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

            var grupoId = await db.Modulos.Where(g => g.Slug == SlugGrupoNominas && g.Activo)
                .Select(g => (Guid?)g.Id).FirstOrDefaultAsync(ct);
            var m = Modulo.Crear(grupoId, SlugNominas, "Nóminas", "Nóminas de personal publicadas por la institución.", 1,
                visible: true, ActorSistema, reloj.GetUtcNow()).Valor!;
            db.Modulos.Add(m);
            await db.SaveChangesAsync(ct);
        }, ct);
    }
}
