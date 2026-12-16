namespace TransparenciaPuertoAdela.Contracts.Publicaciones;

/// <summary>Evento del historial (solo admin). Evento: creada, editada, nueva_version, enviada, aprobada, rechazada, publicada, reemplazada, archivada.</summary>
public sealed record RevisionDto(
    long Id,
    int Version,
    string Evento,
    string? EstadoAnterior,
    string EstadoNuevo,
    Guid? ActorId,
    string? ActorEmail,
    DateTimeOffset InstanteUtc,
    string? Motivo);
