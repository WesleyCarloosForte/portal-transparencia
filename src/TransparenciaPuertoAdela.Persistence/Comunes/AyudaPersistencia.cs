using Microsoft.EntityFrameworkCore;
using Npgsql;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Domain.Comunes;

namespace TransparenciaPuertoAdela.Persistence.Comunes;

internal static class AyudaPersistencia
{
    public static void AgregarAuditorias(PortalDbContext db, TimeProvider reloj, IEnumerable<AuditoriaEvento> eventos)
    {
        foreach (var evento in eventos)
        {
            AgregarAuditoria(db, reloj, evento);
        }
    }

    public static void AgregarAuditoria(PortalDbContext db, TimeProvider reloj, AuditoriaEvento? evento)
    {
        if (evento is null)
        {
            return;
        }

        evento.OcurridoEnUtc = reloj.GetUtcNow().ToUniversalTime();
        evento.ActorEmail = Truncar(evento.ActorEmail, 256);
        evento.UserAgent = Truncar(evento.UserAgent, 256);
        evento.Ip = Truncar(evento.Ip, 64);
        evento.Detalle = Truncar(evento.Detalle, 1000);
        db.AuditoriaEventos.Add(evento);
    }

    /// <summary>
    /// Guarda en una sola transaccion (un solo SaveChanges). Perder una carrera de token o chocar con una
    /// restriccion unica (slug) se informa como <see cref="ConflictoConcurrenciaException"/> (409), nunca se traga otro error.
    /// </summary>
    public static async Task GuardarAsync(PortalDbContext db, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConflictoConcurrenciaException("La fila fue modificada por otra transaccion.", ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg)
        {
            throw new ConflictoConcurrenciaException($"Restriccion unica violada ({pg.ConstraintName}).", ex);
        }
    }

    private static string? Truncar(string? valor, int max) =>
        valor is { Length: var n } && n > max ? valor[..max] : valor;
}
