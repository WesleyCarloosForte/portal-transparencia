namespace TransparenciaPuertoAdela.Domain.Publicaciones;

/// <summary>Estado de la version de trabajo de una ficha.</summary>
public enum EstadoPublicacion
{
    Draft,
    InReview,
    Approved,
    Rejected,
    Published,
    Archived,
}
