namespace TransparenciaPuertoAdela.Domain.Modulos;

/// <summary>Proyeccion minima de un modulo para resolver la jerarquia sin cargar entidades.</summary>
public sealed record NodoModulo(Guid Id, Guid? ParentId, string Slug, bool Activo, bool Visible)
{
    public bool EsPublico => Activo && Visible;
}
