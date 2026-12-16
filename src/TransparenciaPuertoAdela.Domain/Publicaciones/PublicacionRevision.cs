namespace TransparenciaPuertoAdela.Domain.Publicaciones;

/// <summary>
/// Fila del historial append-only (la BD rechaza UPDATE, DELETE y TRUNCATE). El <c>Snapshot</c> es una copia de la
/// version al momento del evento; el publico lee solo el de <c>evento = publicada</c> y <c>version = version_publicada</c>.
/// Las columnas de filtro (tipo, dependencia, periodo, slugs) son copia del snapshot para buscar sin parsear JSON.
/// </summary>
public sealed class PublicacionRevision
{
    public long Id { get; set; }
    public Guid PublicacionId { get; set; }
    public int Version { get; set; }
    public string Evento { get; set; } = string.Empty;
    public string? EstadoAnterior { get; set; }
    public string EstadoNuevo { get; set; } = string.Empty;
    public Guid? ActorId { get; set; }
    public string? ActorEmail { get; set; }
    public DateTimeOffset InstanteUtc { get; set; }
    public string? Motivo { get; set; }

    /// <summary>JSON del <see cref="SnapshotPublicacion"/>. Nulo solo mientras es una <c>reemplazada</c> pendiente de completar.</summary>
    public string? Snapshot { get; set; }

    public string? TipoDocumento { get; set; }
    public string? Dependencia { get; set; }
    public int? AnioPeriodo { get; set; }
    public int? NumeroPeriodo { get; set; }
    public string[] ModulosSlugs { get; set; } = [];

    /// <summary>Tipo de periodo del snapshot. Columna generada por la BD (solo lectura): sirve para ordenar y filtrar.</summary>
    public string? TipoPeriodo { get; private set; }

    /// <summary>Fecha del documento del snapshot como entero aaaammdd (nulo si no tiene). Columna generada por la BD (solo lectura).</summary>
    public int? FechaDocumentoNum { get; private set; }

    /// <summary>Texto normalizado (sin acentos, minusculas) para la busqueda; lo calcula un trigger de BD.</summary>
    public string? TextoBusqueda { get; set; }

    public static PublicacionRevision Crear(
        Guid publicacionId, int version, string evento, EstadoPublicacion? anterior, EstadoPublicacion nuevo,
        ActorPublicacion actor, DateTimeOffset ahora, string? motivo, SnapshotPublicacion? snapshot)
    {
        var r = new PublicacionRevision
        {
            PublicacionId = publicacionId,
            Version = version,
            Evento = evento,
            EstadoAnterior = anterior?.Texto(),
            EstadoNuevo = nuevo.Texto(),
            ActorId = actor.Id,
            ActorEmail = actor.Email,
            InstanteUtc = ahora,
            Motivo = string.IsNullOrWhiteSpace(motivo) ? null : motivo.Trim(),
        };
        if (snapshot is not null)
        {
            r.Snapshot = snapshot.ToJson();
            r.TipoDocumento = snapshot.TipoDocumento;
            r.Dependencia = snapshot.Dependencia;
            r.AnioPeriodo = snapshot.AnioPeriodo;
            r.NumeroPeriodo = snapshot.NumeroPeriodo;
            r.ModulosSlugs = snapshot.Modulos.Select(m => m.Slug).ToArray();
        }

        return r;
    }

    /// <summary>Completa una revision <c>reemplazada</c> con el contenido de la <c>publicada</c> de esa version.</summary>
    public void CompletarDesde(PublicacionRevision origen)
    {
        Snapshot = origen.Snapshot;
        TipoDocumento = origen.TipoDocumento;
        Dependencia = origen.Dependencia;
        AnioPeriodo = origen.AnioPeriodo;
        NumeroPeriodo = origen.NumeroPeriodo;
        ModulosSlugs = origen.ModulosSlugs;
    }
}
