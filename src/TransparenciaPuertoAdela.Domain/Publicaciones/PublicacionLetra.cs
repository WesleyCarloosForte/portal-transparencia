using TransparenciaPuertoAdela.Domain.Modulos;

namespace TransparenciaPuertoAdela.Domain.Publicaciones;

/// <summary>Vinculo N:M entre una publicacion y una letra/inciso de un modulo de ley.</summary>
public sealed class PublicacionLetra
{
    public Guid PublicacionId { get; private set; }
    public Guid ModuloLetraId { get; private set; }
    public ModuloLetra? ModuloLetra { get; private set; }

    private PublicacionLetra()
    {
    }
}
