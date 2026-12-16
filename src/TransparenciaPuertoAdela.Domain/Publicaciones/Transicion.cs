namespace TransparenciaPuertoAdela.Domain.Publicaciones;

/// <summary>Efecto de una transicion valida de la maquina de estados.</summary>
public sealed record Transicion(EstadoPublicacion Nuevo, string Evento, bool IncrementaVersion);
