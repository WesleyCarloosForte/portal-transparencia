using Microsoft.EntityFrameworkCore;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Domain.Contenidos;
using TransparenciaPuertoAdela.Persistence.Comunes;

namespace TransparenciaPuertoAdela.Persistence.Contenidos;

public sealed class ContenidoRepositorio(PortalDbContext db, TimeProvider reloj) : IContenidoRepositorio
{
    public async Task<IReadOnlyList<ContenidoInstitucional>> ListarAsync(string? grupo, CancellationToken ct = default) =>
        await Ordenado(db.ContenidosInstitucionales.AsNoTracking().Where(c => grupo == null || c.Grupo == grupo)).ToListAsync(ct);

    public async Task<IReadOnlyList<ContenidoInstitucional>> ListarPublicosAsync(string? grupo, CancellationToken ct = default) =>
        await Ordenado(db.ContenidosInstitucionales.AsNoTracking().Where(c => c.Visible && (grupo == null || c.Grupo == grupo)))
            .ToListAsync(ct);

    public Task<ContenidoInstitucional?> ObtenerAsync(Guid id, CancellationToken ct = default) =>
        db.ContenidosInstitucionales.FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<bool> ExisteClaveAsync(string clave, CancellationToken ct = default) =>
        db.ContenidosInstitucionales.AnyAsync(c => c.Clave == clave, ct);

    public async Task AgregarAsync(ContenidoInstitucional contenido, AuditoriaEvento? auditoria, CancellationToken ct = default)
    {
        db.ContenidosInstitucionales.Add(contenido);
        AyudaPersistencia.AgregarAuditoria(db, reloj, auditoria);
        await AyudaPersistencia.GuardarAsync(db, ct);
    }

    public async Task GuardarAsync(ContenidoInstitucional contenido, AuditoriaEvento? auditoria, CancellationToken ct = default)
    {
        AyudaPersistencia.AgregarAuditoria(db, reloj, auditoria);
        await AyudaPersistencia.GuardarAsync(db, ct);
    }

    private static IOrderedQueryable<ContenidoInstitucional> Ordenado(IQueryable<ContenidoInstitucional> q) =>
        q.OrderBy(c => c.Grupo).ThenBy(c => c.Orden).ThenBy(c => c.Titulo).ThenBy(c => c.Clave);
}
