using TransparenciaPuertoAdela.Contracts.Auditoria;
using TransparenciaPuertoAdela.Contracts.Common;

namespace TransparenciaPuertoAdela.Domain.Auditoria;

/// <summary>Puerto de persistencia de auditoria (append-only).</summary>
public interface IAuditoriaRepositorio
{
    Task RegistrarAsync(AuditoriaEvento evento, CancellationToken ct = default);

    Task<PagedResult<AuditoriaEventoDto>> ConsultarAsync(FiltroAuditoria filtro, CancellationToken ct = default);
}
