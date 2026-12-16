namespace TransparenciaPuertoAdela.Domain.Archivos;

public sealed record ResultadoValidacionArchivo(string TipoValidado, string MimeType, string? Codificacion);
