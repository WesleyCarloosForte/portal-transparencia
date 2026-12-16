using System.IO.Compression;

namespace TransparenciaPuertoAdela.Domain.Archivos.Validacion;

/// <summary>XLSX por estructura interna: ZIP con limites anti ZIP bomb, sin macros.</summary>
public static class ValidadorXlsx
{
    public const int MaxEntradas = 5000;
    public const long MaxDescomprimidoTotal = 300L * 1024 * 1024;
    public const int MaxRatio = 200;

    public static string? Validar(Stream flujo)
    {
        try
        {
            using var zip = new ZipArchive(flujo, ZipArchiveMode.Read, leaveOpen: true);
            if (zip.Entries.Count is 0 or > MaxEntradas)
            {
                return "El XLSX tiene una cantidad de entradas no admitida.";
            }

            long total = 0;
            var nombres = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var e in zip.Entries)
            {
                var n = e.FullName;
                if (n.Contains("..", StringComparison.Ordinal) || n.StartsWith('/') || n.Contains('\\'))
                {
                    return "El XLSX contiene rutas internas no admitidas.";
                }

                total += e.Length;
                if (total > MaxDescomprimidoTotal)
                {
                    return "El XLSX supera el limite de descompresion.";
                }

                if (e.CompressedLength > 0 && e.Length / e.CompressedLength > MaxRatio && e.Length > 1024 * 1024)
                {
                    return "El XLSX tiene una razon de compresion sospechosa.";
                }

                nombres.Add(n);
            }

            if (!nombres.Contains("[Content_Types].xml") || !nombres.Contains("xl/workbook.xml"))
            {
                return "El archivo no tiene estructura de libro XLSX.";
            }

            if (nombres.Any(n => n.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase)
                                 || n.StartsWith("xl/macrosheets/", StringComparison.OrdinalIgnoreCase)
                                 || n.StartsWith("xl/activeX/", StringComparison.OrdinalIgnoreCase)))
            {
                return "El libro contiene macros, que no se admiten.";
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
                return "El libro esta habilitado para macros, que no se admiten.";
            }

            return null;
        }
        catch (InvalidDataException)
        {
            return "El archivo no es un ZIP/XLSX valido.";
        }
    }
}
