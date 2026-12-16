namespace TransparenciaPuertoAdela.Domain.Archivos;

/// <summary>Lista cerrada de tipos que el publico puede ver en linea (Content-Disposition inline); el resto siempre se descarga.</summary>
public static class PoliticaVisualizacion
{
    public static readonly IReadOnlyList<string> TiposEnLinea =
        [TiposArchivo.Pdf, TiposArchivo.Png, TiposArchivo.Jpeg, TiposArchivo.Svg, TiposArchivo.Mp4, TiposArchivo.Csv];

    public static bool PuedeVerseEnLinea(string tipoValidado) => TiposEnLinea.Contains(tipoValidado);
}
