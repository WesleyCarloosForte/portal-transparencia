namespace TransparenciaPuertoAdela.Domain.Archivos;

/// <summary>Estado del escaneo antivirus (D7: se registra desde ya; el escaner se integra antes de produccion).</summary>
public static class EstadosEscaneo
{
    public const string NoEscaneado = "no_escaneado";
    public const string Limpio = "limpio";
    public const string Infectado = "infectado";

    public static readonly IReadOnlyList<string> Todos = [NoEscaneado, Limpio, Infectado];
}
