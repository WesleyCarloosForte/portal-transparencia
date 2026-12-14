using Microsoft.EntityFrameworkCore;
using TransparenciaPuertoAdela.Contracts.Auditoria;
using TransparenciaPuertoAdela.Contracts.Common;
using TransparenciaPuertoAdela.Domain.Auditoria;

namespace TransparenciaPuertoAdela.Persistence.Auditoria;

public sealed class AuditoriaRepositorio(PortalDbContext db, TimeProvider reloj) : IAuditoriaRepositorio
{
    private const int MaxTamano = 100;

    public async Task RegistrarAsync(AuditoriaEvento evento, CancellationToken ct = default)
    {
        evento.OcurridoEnUtc = reloj.GetUtcNow().ToUniversalTime();
        evento.ActorEmail = Truncar(evento.ActorEmail, 256);
        evento.UserAgent = Truncar(evento.UserAgent, 256);
        evento.Ip = Truncar(evento.Ip, 64);
        evento.Detalle = Truncar(evento.Detalle, 1000);
        db.AuditoriaEventos.Add(evento);
        await db.SaveChangesAsync(ct);
    }

    public async Task<PagedResult<AuditoriaEventoDto>> ConsultarAsync(FiltroAuditoria f, CancellationToken ct = default)
    {
        var pagina = Math.Max(1, f.Pagina);
        var tamano = Math.Clamp(f.Tamano, 1, MaxTamano);

        var q = db.AuditoriaEventos.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(f.Accion))
        {
            q = q.Where(e => e.Accion == f.Accion);
        }

        if (!string.IsNullOrWhiteSpace(f.Resultado))
        {
            q = q.Where(e => e.Resultado == f.Resultado);
        }

        if (!string.IsNullOrWhiteSpace(f.Actor))
        {
            var patron = "%" + f.Actor.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            q = q.Where(e => e.ActorEmail != null && EF.Functions.ILike(e.ActorEmail, patron, "\\"));
        }

        if (f.Desde is { } desde)
        {
            q = q.Where(e => e.OcurridoEnUtc >= desde);
        }

        if (f.Hasta is { } hasta)
        {
            q = q.Where(e => e.OcurridoEnUtc <= hasta);
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(e => e.OcurridoEnUtc).ThenByDescending(e => e.Id)
            .Skip((pagina - 1) * tamano).Take(tamano)
            .Select(e => new AuditoriaEventoDto(e.Id, e.OcurridoEnUtc, e.ActorId, e.ActorEmail, e.Accion,
                e.Resultado, e.Entidad, e.EntidadId, e.Ip, e.Detalle))
            .ToListAsync(ct);
        return new PagedResult<AuditoriaEventoDto>(items, total, pagina, tamano);
    }

    private static string? Truncar(string? valor, int max) =>
        valor is null || valor.Length <= max ? valor : valor[..max];
}
