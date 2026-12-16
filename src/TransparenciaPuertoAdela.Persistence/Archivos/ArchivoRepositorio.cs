using Microsoft.EntityFrameworkCore;
using TransparenciaPuertoAdela.Domain.Archivos;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Persistence.Comunes;

namespace TransparenciaPuertoAdela.Persistence.Archivos;

public sealed class ArchivoRepositorio(PortalDbContext db, TimeProvider reloj) : IArchivoRepositorio
{
    public Task<Archivo?> ObtenerAsync(Guid id, CancellationToken ct = default) =>
        db.Archivos.FirstOrDefaultAsync(a => a.Id == id, ct);

    public async Task<IReadOnlyList<Archivo>> ObtenerVariosAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) =>
        await db.Archivos.Where(a => ids.Contains(a.Id)).ToListAsync(ct);

    public Task<string?> BuscarStorageKeyPorSha256Async(string sha256, CancellationToken ct = default) =>
        db.Archivos.AsNoTracking().Where(a => a.Sha256 == sha256)
            .OrderBy(a => a.CreadoEnUtc).Select(a => a.StorageKey).FirstOrDefaultAsync(ct);

    public Task<bool> EsPublicoAsync(Guid archivoId, CancellationToken ct = default)
    {
        var fragmento = $"{{\"archivos\":[{{\"archivoId\":\"{archivoId}\"}}]}}";
        return (from p in db.Publicaciones
                join r in db.PublicacionesRevisiones on p.Id equals r.PublicacionId
                where p.Activo && p.VersionPublicada != null
                      && r.Evento == "publicada" && r.Version == p.VersionPublicada
                      && EF.Functions.JsonContains(r.Snapshot!, fragmento)
                select r.Id).AnyAsync(ct);
    }

    public async Task AgregarAsync(Archivo archivo, AuditoriaEvento? auditoria, CancellationToken ct = default)
    {
        db.Archivos.Add(archivo);
        AyudaPersistencia.AgregarAuditoria(db, reloj, auditoria);
        await AyudaPersistencia.GuardarAsync(db, ct);
    }
}
