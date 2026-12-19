using Microsoft.EntityFrameworkCore;
using TransparenciaPuertoAdela.Contracts.Modulos;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Domain.Modulos;
using TransparenciaPuertoAdela.Domain.Publicaciones;
using TransparenciaPuertoAdela.Persistence.Comunes;

namespace TransparenciaPuertoAdela.Persistence.Modulos;

public sealed class ModuloRepositorio(PortalDbContext db, TimeProvider reloj) : IModuloRepositorio
{
    public async Task<IReadOnlyList<Modulo>> ListarAsync(bool incluirInactivos, CancellationToken ct = default) =>
        await db.Modulos.AsNoTracking()
            .Where(m => incluirInactivos || m.Activo)
            .OrderBy(m => m.Orden).ThenBy(m => m.Nombre)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Modulo>> ListarPublicosAsync(CancellationToken ct = default) =>
        await db.Modulos.AsNoTracking()
            .Where(m => m.Activo && m.Visible)
            .OrderBy(m => m.Orden).ThenBy(m => m.Nombre)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ModuloLetraPublicaDto>> ListarLetrasPublicasPorModuloAsync(Guid moduloId, CancellationToken ct = default) =>
        await db.ModulosLetras.AsNoTracking()
            .Where(ml => ml.ModuloId == moduloId)
            .OrderBy(ml => ml.Orden)
            .Select(ml => new ModuloLetraPublicaDto(
                ml.Id,
                ml.Letra,
                ml.Titulo,
                ml.Orden,
                db.PublicacionesLetras
                    .Where(pl => pl.ModuloLetraId == ml.Id)
                    .Join(db.Publicaciones, pl => pl.PublicacionId, p => p.Id, (pl, p) => p)
                    .Count(p => p.Activo && p.Estado == EstadoPublicacion.Published)))
            .ToListAsync(ct);

    public Task<Modulo?> ObtenerAsync(Guid id, CancellationToken ct = default) =>
        db.Modulos.FirstOrDefaultAsync(m => m.Id == id, ct);

    public Task<Modulo?> ObtenerPublicoPorSlugAsync(string slug, CancellationToken ct = default) =>
        db.Modulos.AsNoTracking().FirstOrDefaultAsync(m => m.Slug == slug && m.Activo && m.Visible, ct);

    public Task<bool> ExisteSlugAsync(string slug, Guid? excluirId, CancellationToken ct = default) =>
        db.Modulos.AnyAsync(m => m.Slug == slug && (excluirId == null || m.Id != excluirId), ct);

    public async Task<IReadOnlyDictionary<Guid, Guid?>> ObtenerMapaPadresAsync(CancellationToken ct = default) =>
        await db.Modulos.AsNoTracking().ToDictionaryAsync(m => m.Id, m => m.ParentId, ct);

    public async Task AgregarAsync(Modulo modulo, AuditoriaEvento? auditoria, CancellationToken ct = default)
    {
        db.Modulos.Add(modulo);
        AyudaPersistencia.AgregarAuditoria(db, reloj, auditoria);
        await AyudaPersistencia.GuardarAsync(db, ct);
    }

    public async Task GuardarAsync(Modulo modulo, AuditoriaEvento? auditoria, CancellationToken ct = default)
    {
        AyudaPersistencia.AgregarAuditoria(db, reloj, auditoria);
        await AyudaPersistencia.GuardarAsync(db, ct);
    }
}
