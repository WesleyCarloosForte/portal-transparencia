namespace TransparenciaPuertoAdela.Domain.Archivos.Validacion;

/// <summary>PPTX por estructura interna: misma proteccion que XLSX (anti ZIP bomb, sin macros ni ActiveX) y parte de presentacion.</summary>
public static class ValidadorPptx
{
    public static string? Validar(Stream flujo) =>
        ValidadorOoxml.Validar(flujo, "PPTX", "ppt/presentation.xml", "presentacion PPTX", "ppt/activeX/");
}
