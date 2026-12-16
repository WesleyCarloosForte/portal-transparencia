namespace TransparenciaPuertoAdela.Domain.Archivos;

public interface IArchivoRepositorio
{
    Task<Archivo?> ObtenerAsync(Guid id, CancellationToken ct = default);

    Task<IReadOnlyList<Archivo>> ObtenerVariosAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);

    /// <summary>Clave de almacenamiento de un contenido ya guardado (para reutilizar la copia en disco), o nulo.</summary>
    Task<string?> BuscarStorageKeyPorSha256Async(string sha256, CancellationToken ct = default);

    /// <summary>
    /// Un archivo es publico solo si esta en el snapshot de la version publicada de una publicacion activa.
    /// </summary>
    Task<bool> EsPublicoAsync(Guid archivoId, CancellationToken ct = default);

    /// <summary>Siempre agrega una fila nueva (una por carga); la copia en disco se reutiliza por <c>storage_key</c>.</summary>
    Task AgregarAsync(Archivo archivo, Auditoria.AuditoriaEvento? auditoria, CancellationToken ct = default);
}
