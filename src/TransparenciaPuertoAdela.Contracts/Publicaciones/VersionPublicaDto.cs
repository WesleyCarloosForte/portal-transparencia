namespace TransparenciaPuertoAdela.Contracts.Publicaciones;

/// <summary>Historial publico: solo numero de version e instante, sin actores.</summary>
public sealed record VersionPublicaDto(int Version, DateTimeOffset PublicadoEnUtc);
