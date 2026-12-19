using TransparenciaPuertoAdela.Contracts.Common;
using TransparenciaPuertoAdela.Contracts.Publicaciones;
using TransparenciaPuertoAdela.Domain.Auditoria;

namespace TransparenciaPuertoAdela.Domain.Publicaciones;

/// <summary>
/// Puerto de persistencia de publicaciones. Todo cambio guarda ficha, revisiones pendientes y auditoria en UNA
/// transaccion. Lanza <c>ConflictoConcurrenciaException</c> si otra transaccion modifico la ficha (token).
/// </summary>
public interface IPublicacionRepositorio
{
    /// <summary>Ficha con modulos y archivos cargados (para operar sobre ella).</summary>
    Task<Publicacion?> ObtenerAsync(Guid id, CancellationToken ct = default);

    Task AgregarAsync(Publicacion publicacion, AuditoriaEvento? auditoria, CancellationToken ct = default);

    /// <summary>Persiste los cambios de la ficha, sus <c>RevisionesPendientes</c> y la auditoria.</summary>
    Task GuardarAsync(Publicacion publicacion, AuditoriaEvento? auditoria, CancellationToken ct = default);

    /// <summary>Persiste los cambios de la ficha, sus <c>RevisionesPendientes</c> y multiples eventos de auditoria en la misma transaccion.</summary>
    Task GuardarConAuditoriasAsync(Publicacion publicacion, IReadOnlyList<AuditoriaEvento> auditorias, CancellationToken ct = default);

    Task<PagedResult<PublicacionResumenDto>> ListarAdminAsync(FiltroPublicacionesAdmin filtro, CancellationToken ct = default);

    Task<PublicacionDetalleDto?> ObtenerDetalleAdminAsync(Guid id, CancellationToken ct = default);

    /// <summary>El archivo esta en la version de trabajo o en el snapshot publicado de ESA ficha.</summary>
    Task<bool> ArchivoPerteneceAFichaAsync(Guid publicacionId, Guid archivoId, CancellationToken ct = default);

    /// <summary>El archivo esta adjunto (version de trabajo) a alguna ficha creada por el usuario.</summary>
    Task<bool> ArchivoPerteneceAFichasDeAsync(Guid archivoId, Guid usuarioId, CancellationToken ct = default);

    Task<PagedResult<PublicacionPublicaResumenDto>> BuscarPublicasAsync(FiltroPublicacionesPublicas filtro, CancellationToken ct = default);

    /// <summary>
    /// Publicaciones publicas distintas por modulo publico (clave: slug), incluidos sus descendientes publicos; mismas reglas
    /// que <see cref="BuscarPublicasAsync"/> con ModuloSlug. Una sola consulta de conteo, sin N+1.
    /// </summary>
    Task<IReadOnlyDictionary<string, int>> TotalesPublicosPorModuloAsync(CancellationToken ct = default);

    /// <summary>Opciones de filtro (con conteos) del listado publico; ignora Pagina, Tamano y Orden.</summary>
    Task<FiltrosPublicosDto> ObtenerFiltrosPublicosAsync(FiltroPublicacionesPublicas filtro, CancellationToken ct = default);

    /// <summary>
    /// Por id o por slugId. Nulo si nunca se publico o esta archivada sin haberse publicado.
    /// Si estuvo publicada y esta archivada: estado "retirada", sin archivos.
    /// </summary>
    Task<PublicacionPublicaDetalleDto?> ObtenerPublicaAsync(string idOSlugId, CancellationToken ct = default);

    /// <summary>
    /// Archivo descargable por el publico: solo si esta en el snapshot publicado de esa ficha activa.
    /// Devuelve (storageKey, nombre mostrado, mime) o nulo.
    /// </summary>
    Task<ArchivoPublicoDescarga?> ObtenerArchivoPublicoAsync(Guid publicacionId, Guid archivoId, CancellationToken ct = default);
}
