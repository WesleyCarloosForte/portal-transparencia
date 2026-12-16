using TransparenciaPuertoAdela.Domain.Archivos;

namespace TransparenciaPuertoAdela.Domain.Publicaciones;

public sealed record AdjuntoPublicacion(Archivo Archivo, int Orden, string? Etiqueta);
