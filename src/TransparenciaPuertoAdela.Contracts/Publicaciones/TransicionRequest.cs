namespace TransparenciaPuertoAdela.Contracts.Publicaciones;

/// <summary>Cuerpo de enviar-revision, aprobar, rechazar, publicar y archivar. El motivo es opcional en todas.</summary>
public sealed record TransicionRequest(int VersionEsperada, string? Motivo = null);
