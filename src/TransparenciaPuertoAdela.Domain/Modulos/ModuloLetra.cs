namespace TransparenciaPuertoAdela.Domain.Modulos;

/// <summary>Inciso o letra oficial asociada a un modulo de ley (ej. Ley 5189 o Ley 5282).</summary>
public sealed class ModuloLetra
{
    public const int LetraMaxima = 5;
    public const int TituloMaximo = 300;

    public Guid Id { get; private set; }
    public Guid ModuloId { get; private set; }
    public string Letra { get; private set; } = string.Empty;
    public string Titulo { get; private set; } = string.Empty;
    public int Orden { get; private set; }

    private ModuloLetra()
    {
    }
}
