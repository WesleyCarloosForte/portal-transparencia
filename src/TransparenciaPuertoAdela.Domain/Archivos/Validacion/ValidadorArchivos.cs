using TransparenciaPuertoAdela.Domain.Archivos.Csv;
using TransparenciaPuertoAdela.Domain.Comunes;

namespace TransparenciaPuertoAdela.Domain.Archivos.Validacion;

/// <summary>
/// Valida por contenido, no por extension: firma (PDF, PNG, JPEG, MP4), estructura interna (XLSX, PPTX, XLS, SVG) y reglas propias
/// del CSV. La extension debe coincidir con el tipo detectado. No altera ni normaliza el archivo.
/// </summary>
public static class ValidadorArchivos
{
    public static ResultadoDominio<ResultadoValidacionArchivo> Validar(
        ArchivoTemporal temporal, string nombreOriginal, string? codificacion, bool confirmarCodificacion, string? separador)
    {
        var ext = Path.GetExtension(nombreOriginal).TrimStart('.').ToLowerInvariant();
        using var f = temporal.Abrir();
        var cab = new byte[16];
        var leidos = f.Read(cab, 0, cab.Length);
        var inicio = cab.AsSpan(0, leidos);

        string? tipo = null;
        string[] extensionesOk = [];
        if (inicio.Length >= 5 && inicio[..5].SequenceEqual("%PDF-"u8))
        {
            (tipo, extensionesOk) = (TiposArchivo.Pdf, ["pdf"]);
        }
        else if (inicio.Length >= 8 && inicio[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }))
        {
            (tipo, extensionesOk) = (TiposArchivo.Png, ["png"]);
        }
        else if (inicio.Length >= 3 && inicio[0] == 0xFF && inicio[1] == 0xD8 && inicio[2] == 0xFF)
        {
            (tipo, extensionesOk) = (TiposArchivo.Jpeg, ["jpg", "jpeg"]);
        }
        else if (inicio.Length >= 4 && inicio[0] == 0x50 && inicio[1] == 0x4B && inicio[2] == 0x03 && inicio[3] == 0x04)
        {
            // Contenedor ZIP: la extension decide entre los paquetes OOXML admitidos; cada validador exige su parte principal.
            (tipo, extensionesOk) = ext == "pptx"
                ? (TiposArchivo.Pptx, new[] { "pptx" })
                : (TiposArchivo.Xlsx, new[] { "xlsx" });
        }
        else if (ValidadorMp4.TieneFirma(inicio))
        {
            (tipo, extensionesOk) = (TiposArchivo.Mp4, ["mp4"]);
        }
        else if (ValidadorXls.TieneFirma(inicio))
        {
            (tipo, extensionesOk) = (TiposArchivo.Xls, ["xls"]);
        }

        if (tipo is null)
        {
            if (ext == "svg")
            {
                f.Position = 0;
                var errorSvg = ValidadorSvg.Validar(f);
                return errorSvg is null
                    ? ResultadoDominio<ResultadoValidacionArchivo>.Ok(
                        new ResultadoValidacionArchivo(TiposArchivo.Svg, MimesArchivo.De(TiposArchivo.Svg), null))
                    : Falla("archivo", errorSvg);
            }

            if (ext != "csv")
            {
                return Falla("archivo", "Tipo de archivo no admitido (PDF, CSV, XLS, XLSX, PPTX, PNG, JPEG, MP4, SVG).");
            }

            var csv = ValidadorCsv.Validar(temporal.Ruta, codificacion, confirmarCodificacion, separador);
            return csv.EsOk
                ? ResultadoDominio<ResultadoValidacionArchivo>.Ok(
                    new ResultadoValidacionArchivo(TiposArchivo.Csv, MimesArchivo.De(TiposArchivo.Csv), csv.Valor!.Codificacion))
                : ResultadoDominio<ResultadoValidacionArchivo>.Falla(csv.Error!);
        }

        if (!extensionesOk.Contains(ext))
        {
            return Falla("archivo", $"La extension .{ext} no coincide con el contenido detectado ({tipo}).");
        }

        f.Position = 0;
        var error = tipo switch
        {
            TiposArchivo.Xlsx => ValidadorXlsx.Validar(f),
            TiposArchivo.Xls => ValidadorXls.Validar(f),
            TiposArchivo.Pptx => ValidadorPptx.Validar(f),
            TiposArchivo.Mp4 => ValidadorMp4.Validar(f),
            _ => null,
        };
        return error is null
            ? ResultadoDominio<ResultadoValidacionArchivo>.Ok(new ResultadoValidacionArchivo(tipo, MimesArchivo.De(tipo), null))
            : Falla("archivo", error);
    }

    private static ResultadoDominio<ResultadoValidacionArchivo> Falla(string campo, string mensaje) =>
        ResultadoDominio<ResultadoValidacionArchivo>.Falla(CodigoError.ArchivoInvalido, mensaje,
            new Dictionary<string, string[]> { [campo] = [mensaje] });
}
