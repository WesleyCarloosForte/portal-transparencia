using System.Text;

namespace TransparenciaPuertoAdela.Domain.Archivos.Validacion;

/// <summary>
/// XLS (OLE2/CFB) por estructura: recorre el directorio y exige el flujo Workbook/Book. La firma OLE2 sola
/// tambien la usan .doc, .msg, etc. Rechaza libros con proyecto VBA (macros).
/// </summary>
public static class ValidadorXls
{
    private static readonly byte[] Firma = [0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1];
    private const uint FinDeCadena = 0xFFFFFFFE;
    private const uint SectorLibre = 0xFFFFFFFF;

    public static bool TieneFirma(ReadOnlySpan<byte> inicio) =>
        inicio.Length >= 8 && inicio[..8].SequenceEqual(Firma);

    public static string? Validar(Stream f)
    {
        try
        {
            if (f.Length < 1536)
            {
                return "El XLS es demasiado pequeno para ser un libro.";
            }

            var h = new byte[512];
            f.Position = 0;
            f.ReadExactly(h);
            if (!TieneFirma(h))
            {
                return "El XLS no tiene firma OLE2.";
            }

            int shift = BitConverter.ToUInt16(h, 0x1E);
            if (shift is not (9 or 12))
            {
                return "El XLS tiene un tamano de sector no admitido.";
            }

            var tamSector = 1 << shift;
            var totalSectores = (f.Length - tamSector) / tamSector + 1;
            var numFat = BitConverter.ToUInt32(h, 0x2C);
            var primerDir = BitConverter.ToUInt32(h, 0x30);
            var primerDifat = BitConverter.ToUInt32(h, 0x44);
            var numDifat = BitConverter.ToUInt32(h, 0x48);
            if (numFat == 0 || numFat > totalSectores)
            {
                return "El XLS tiene una tabla FAT invalida.";
            }

            var sectoresFat = new List<uint>();
            for (var i = 0; i < 109 && sectoresFat.Count < numFat; i++)
            {
                var s = BitConverter.ToUInt32(h, 0x4C + i * 4);
                if (s != SectorLibre)
                {
                    sectoresFat.Add(s);
                }
            }

            var sigDifat = primerDifat;
            for (uint i = 0; i < numDifat && sigDifat < FinDeCadena && sectoresFat.Count < numFat; i++)
            {
                var buf = LeerSector(f, sigDifat, tamSector);
                if (buf is null)
                {
                    return "El XLS tiene una cadena DIFAT invalida.";
                }

                for (var j = 0; j < tamSector / 4 - 1 && sectoresFat.Count < numFat; j++)
                {
                    var s = BitConverter.ToUInt32(buf, j * 4);
                    if (s != SectorLibre)
                    {
                        sectoresFat.Add(s);
                    }
                }

                sigDifat = BitConverter.ToUInt32(buf, tamSector - 4);
            }

            var fat = new List<uint>();
            foreach (var s in sectoresFat)
            {
                var buf = LeerSector(f, s, tamSector);
                if (buf is null)
                {
                    return "El XLS tiene un sector FAT fuera de rango.";
                }

                for (var j = 0; j < tamSector / 4; j++)
                {
                    fat.Add(BitConverter.ToUInt32(buf, j * 4));
                }
            }

            var nombres = new List<(string Nombre, byte Tipo)>();
            var actual = primerDir;
            var visitados = 0;
            while (actual < FinDeCadena)
            {
                if (++visitados > totalSectores || actual >= fat.Count)
                {
                    return "El XLS tiene un directorio corrupto.";
                }

                var buf = LeerSector(f, actual, tamSector);
                if (buf is null)
                {
                    return "El XLS tiene un directorio fuera de rango.";
                }

                for (var o = 0; o + 128 <= buf.Length; o += 128)
                {
                    int len = BitConverter.ToUInt16(buf, o + 0x40);
                    var tipo = buf[o + 0x42];
                    if (tipo is 0 || len < 2 || len > 64)
                    {
                        continue;
                    }

                    nombres.Add((Encoding.Unicode.GetString(buf, o, len - 2), tipo));
                }

                actual = fat[(int)actual];
            }

            if (!nombres.Any(n => n.Tipo == 2 && n.Nombre is "Workbook" or "Book"))
            {
                return "El archivo OLE2 no es un libro XLS (falta el flujo Workbook).";
            }

            if (nombres.Any(n => n.Nombre is "VBA" or "_VBA_PROJECT_CUR" or "_VBA_PROJECT" or "Macros"))
            {
                return "El libro contiene macros, que no se admiten.";
            }

            return null;
        }
        catch (Exception ex) when (ex is EndOfStreamException or IOException or ArgumentException)
        {
            return "El archivo XLS esta truncado o corrupto.";
        }
    }

    private static byte[]? LeerSector(Stream f, uint indice, int tam)
    {
        var pos = ((long)indice + 1) * tam;
        if (pos + tam > f.Length)
        {
            return null;
        }

        f.Position = pos;
        var b = new byte[tam];
        f.ReadExactly(b);
        return b;
    }
}
