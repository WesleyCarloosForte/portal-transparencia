using TransparenciaPuertoAdela.Contracts.Common;
using TransparenciaPuertoAdela.Contracts.Publicaciones;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Domain.Publicaciones;

namespace TransparenciaPuertoAdela.UnitTests.Dominio;

/// <summary>Doble de prueba en memoria para verificar las auditorias emitidas en la misma llamada de guardado.</summary>
internal sealed class PublicacionRepositorioEspia(Publicacion ficha) : IPublicacionRepositorio
{
    public int TotalGuardados { get; private set; }
    public List<AuditoriaEvento> AuditoriasGuardadas { get; } = [];

    public Task<Publicacion?> ObtenerAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(id == ficha.Id ? ficha : null);

    public Task AgregarAsync(Publicacion publicacion, AuditoriaEvento? auditoria, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task GuardarAsync(Publicacion publicacion, AuditoriaEvento? auditoria, CancellationToken ct = default) =>
        GuardarConAuditoriasAsync(publicacion, auditoria is null ? [] : [auditoria], ct);

    public Task GuardarConAuditoriasAsync(Publicacion publicacion, IReadOnlyList<AuditoriaEvento> auditorias, CancellationToken ct = default)
    {
        TotalGuardados++;
        AuditoriasGuardadas.AddRange(auditorias);
        publicacion.LimpiarPendientes();
        return Task.CompletedTask;
    }

    public Task<PagedResult<PublicacionResumenDto>> ListarAdminAsync(FiltroPublicacionesAdmin filtro, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task<PublicacionDetalleDto?> ObtenerDetalleAdminAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult<PublicacionDetalleDto?>(id != ficha.Id
            ? null
            : new PublicacionDetalleDto(
                ficha.Id, ficha.SlugId, ficha.Titulo, ficha.Resumen, ficha.Referencia, ficha.Procedencia,
                ficha.TipoDocumento, ficha.Dependencia, ficha.FechaDocumento, ficha.TipoPeriodo, ficha.AnioPeriodo,
                ficha.NumeroPeriodo, ficha.Estado.Texto(), ficha.VersionActual, ficha.VersionPublicada,
                ficha.PublicadoEnUtc, ficha.Activo, ficha.TokenConcurrencia, ficha.CreadoPor, ficha.EditadoPor,
                ficha.CreadoEnUtc, ficha.ActualizadoEnUtc, [], [], []));

    public Task<bool> ArchivoPerteneceAFichaAsync(Guid publicacionId, Guid archivoId, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task<bool> ArchivoPerteneceAFichasDeAsync(Guid archivoId, Guid usuarioId, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task<PagedResult<PublicacionPublicaResumenDto>> BuscarPublicasAsync(FiltroPublicacionesPublicas filtro, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task<IReadOnlyDictionary<string, int>> TotalesPublicosPorModuloAsync(CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task<FiltrosPublicosDto> ObtenerFiltrosPublicosAsync(FiltroPublicacionesPublicas filtro, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task<PublicacionPublicaDetalleDto?> ObtenerPublicaAsync(string idOSlugId, CancellationToken ct = default) =>
        throw new NotSupportedException();

    public Task<ArchivoPublicoDescarga?> ObtenerArchivoPublicoAsync(Guid publicacionId, Guid archivoId, CancellationToken ct = default) =>
        throw new NotSupportedException();
}
