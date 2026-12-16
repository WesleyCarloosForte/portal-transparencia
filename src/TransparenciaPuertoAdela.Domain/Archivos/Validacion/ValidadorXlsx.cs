namespace TransparenciaPuertoAdela.Domain.Archivos.Validacion;

/// <summary>XLSX por estructura interna: ZIP con limites anti ZIP bomb, sin macros (ver <see cref="ValidadorOoxml"/>).</summary>
public static class ValidadorXlsx
{
    public static string? Validar(Stream flujo) =>
        ValidadorOoxml.Validar(flujo, "XLSX", "xl/workbook.xml", "libro XLSX", "xl/macrosheets/", "xl/activeX/");
}
