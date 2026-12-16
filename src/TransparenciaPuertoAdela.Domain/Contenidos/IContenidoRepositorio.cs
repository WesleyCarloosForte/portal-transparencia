namespace TransparenciaPuertoAdela.Domain.Contenidos;

/// <summary>Puerto de persistencia de contenidos institucionales. <c>GuardarAsync</c> lanza <c>ConflictoConcurrenciaException</c> si el token cambio.</summary>
public interface IContenidoRepositorio
{
    /// <summary>Todos (visibles y ocultos), filtrados opcionalmente por grupo, en orden estable.</summary>
    Task<IReadOnlyList<ContenidoInstitucional>> ListarAsync(string? grupo, CancellationToken ct = default);

    Task<IReadOnlyList<ContenidoInstitucional>> ListarPublicosAsync(string? grupo, CancellationToken ct = default);

    Task<ContenidoInstitucional?> ObtenerAsync(Guid id, CancellationToken ct = default);

    Task<bool> ExisteClaveAsync(string clave, CancellationToken ct = default);

    Task AgregarAsync(ContenidoInstitucional contenido, Auditoria.AuditoriaEvento? auditoria, CancellationToken ct = default);

    Task GuardarAsync(ContenidoInstitucional contenido, Auditoria.AuditoriaEvento? auditoria, CancellationToken ct = default);
}
