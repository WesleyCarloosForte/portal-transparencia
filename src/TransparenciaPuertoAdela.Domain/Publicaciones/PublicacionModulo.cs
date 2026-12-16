using TransparenciaPuertoAdela.Domain.Modulos;

namespace TransparenciaPuertoAdela.Domain.Publicaciones;

/// <summary>Vinculo de la version de trabajo con un modulo (N:M).</summary>
public sealed class PublicacionModulo
{
    public Guid PublicacionId { get; set; }
    public Guid ModuloId { get; set; }
    public Modulo? Modulo { get; set; }
}
