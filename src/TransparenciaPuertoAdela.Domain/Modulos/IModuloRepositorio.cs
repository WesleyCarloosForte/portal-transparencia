using TransparenciaPuertoAdela.Contracts.Modulos;

namespace TransparenciaPuertoAdela.Domain.Modulos;

/// <summary>Puerto de persistencia de modulos. <c>GuardarAsync</c> lanza <c>ConflictoConcurrenciaException</c> si el token cambio.</summary>
public interface IModuloRepositorio
{
    Task<IReadOnlyList<Modulo>> ListarAsync(bool incluirInactivos, CancellationToken ct = default);

    Task<IReadOnlyList<Modulo>> ListarPublicosAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ModuloLetraPublicaDto>> ListarLetrasPublicasPorModuloAsync(Guid moduloId, CancellationToken ct = default);

    Task<Modulo?> ObtenerAsync(Guid id, CancellationToken ct = default);

    Task<Modulo?> ObtenerPublicoPorSlugAsync(string slug, CancellationToken ct = default);

    Task<bool> ExisteSlugAsync(string slug, Guid? excluirId, CancellationToken ct = default);

    /// <summary>Mapa id -> padre de todos los modulos (para detectar ciclos).</summary>
    Task<IReadOnlyDictionary<Guid, Guid?>> ObtenerMapaPadresAsync(CancellationToken ct = default);

    Task AgregarAsync(Modulo modulo, Auditoria.AuditoriaEvento? auditoria, CancellationToken ct = default);

    /// <summary>Persiste los cambios del modulo y su auditoria en una sola transaccion.</summary>
    Task GuardarAsync(Modulo modulo, Auditoria.AuditoriaEvento? auditoria, CancellationToken ct = default);
}
