using TransparenciaPuertoAdela.Domain.Archivos;

namespace TransparenciaPuertoAdela.Domain.Publicaciones;

/// <summary>Vinculo de la version de trabajo con un archivo (N:M), con orden, etiqueta y nombre mostrado.</summary>
public sealed class PublicacionArchivo
{
    public Guid PublicacionId { get; set; }
    public Guid ArchivoId { get; set; }
    public int Orden { get; set; }
    public string? Etiqueta { get; set; }
    public string NombreEnPublicacion { get; set; } = string.Empty;
    public Archivo? Archivo { get; set; }
}
