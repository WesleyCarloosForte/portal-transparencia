namespace TransparenciaPuertoAdela.Domain.Archivos.Validacion;

public static class MimesArchivo
{
    public static string De(string tipo) => tipo switch
    {
        TiposArchivo.Pdf => "application/pdf",
        TiposArchivo.Csv => "text/csv",
        TiposArchivo.Xls => "application/vnd.ms-excel",
        TiposArchivo.Xlsx => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        TiposArchivo.Png => "image/png",
        TiposArchivo.Jpeg => "image/jpeg",
        TiposArchivo.Pptx => "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        TiposArchivo.Mp4 => "video/mp4",
        TiposArchivo.Svg => "image/svg+xml",
        _ => "application/octet-stream",
    };
}
