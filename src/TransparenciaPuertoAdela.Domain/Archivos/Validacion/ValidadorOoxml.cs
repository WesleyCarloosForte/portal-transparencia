using System.IO.Compression;

namespace TransparenciaPuertoAdela.Domain.Archivos.Validacion;

/// <summary>
/// Proteccion comun de paquetes OOXML (XLSX, PPTX): ZIP con limites anti ZIP bomb, rutas internas seguras,
/// parte principal obligatoria y sin macros ni ActiveX. No altera el archivo.
/// </summary>
internal static class ValidadorOoxml
{
    public const int MaxEntradas = 5000;
    public const long MaxDescomprimidoTotal = 300L * 1024 * 1024;
    public const int MaxRatio = 200;

    public static string? Validar(Stream flujo, string etiqueta, string parteRequerida, string estructura, params string[] prefijosMacro)
    {
        try
        {
            using var zip = new ZipArchive(flujo, ZipArchiveMode.Read, leaveOpen: true);
            if (zip.Entries.Count is 0 or > MaxEntradas)
            {
                return $"El {etiqueta} tiene una cantidad de entradas no admitida.";
            }

            long total = 0;
            var nombres = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var e in zip.Entries)
            {
                var n = e.FullName;
                if (n.Contains("..", StringComparison.Ordinal) || n.StartsWith('/') || n.Contains('\\'))
                {
                    return $"El {etiqueta} contiene rutas internas no admitidas.";
                }

                total += e.Length;
                if (total > MaxDescomprimidoTotal)
                {
                    return $"El {etiqueta} supera el limite de descompresion.";
                }

                if (e.CompressedLength > 0 && e.Length / e.CompressedLength > MaxRatio && e.Length > 1024 * 1024)
                {
                    return $"El {etiqueta} tiene una razon de compresion sospechosa.";
                }

                nombres.Add(n);
            }

            if (!nombres.Contains("[Content_Types].xml") || !nombres.Contains(parteRequerida))
            {
                return $"El archivo no tiene estructura de {estructura}.";
            }

            if (nombres.Any(n => n.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase)
                                 || prefijosMacro.Any(p => n.StartsWith(p, StringComparison.OrdinalIgnoreCase))))
            {
                return $"El {estructura} contiene macros, que no se admiten.";
            }

            var tipos = zip.GetEntry("[Content_Types].xml")!;
            if (tipos.Length > 1024 * 1024)
            {
                return "[Content_Types].xml demasiado grande.";
            }

            using var lector = new StreamReader(tipos.Open());
            var xml = lector.ReadToEnd();
            if (xml.Contains("macroEnabled", StringComparison.OrdinalIgnoreCase))
            {
                return $"El {estructura} esta habilitado para macros, que no se admiten.";
            }

            return null;
        }
        catch (InvalidDataException)
        {
            return $"El archivo no es un ZIP/{etiqueta} valido.";
        }
    }
}
