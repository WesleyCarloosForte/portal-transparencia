namespace TransparenciaPuertoAdela.Contracts.Publicaciones;

public sealed record ArchivoAdjuntoRequest(Guid ArchivoId, int Orden, string? Etiqueta);
