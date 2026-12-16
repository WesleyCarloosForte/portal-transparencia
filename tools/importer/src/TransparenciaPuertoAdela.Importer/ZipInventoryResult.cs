namespace TransparenciaPuertoAdela.Importer;

public sealed record ZipInventoryResult(
    IReadOnlyList<ZipInventoryRow> Rows,
    ZipInventorySummary Summary,
    IReadOnlyList<string> EntradasFueraDeInventario,
    IReadOnlyList<string> DeclaradoVacio);
