namespace TransparenciaPuertoAdela.Importer;

/// <summary>Error que detiene todo el inventario (robots, semilla, anti-bot).</summary>
public sealed class InventoryAbortException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
