using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using TransparenciaPuertoAdela.Domain.Archivos;

namespace TransparenciaPuertoAdela.UnitTests.Dominio;

/// <summary>Fabrica archivos sinteticos en disco y su <see cref="ArchivoTemporal"/> (datos ficticios).</summary>
internal sealed class ArchivoFalso : IDisposable
{
    private readonly string _ruta = Path.Combine(Path.GetTempPath(), "uf-" + Guid.NewGuid().ToString("N"));

    public ArchivoTemporal Crear(byte[] contenido)
    {
        File.WriteAllBytes(_ruta, contenido);
        return new ArchivoTemporal(_ruta, Convert.ToHexStringLower(SHA256.HashData(contenido)), contenido.Length);
    }

    public ArchivoTemporal Texto(string texto, Encoding? enc = null, bool bom = false)
    {
        var e = enc ?? new UTF8Encoding(false);
        var bytes = e.GetBytes(texto);
        return Crear(bom ? [0xEF, 0xBB, 0xBF, .. bytes] : bytes);
    }

    public void Dispose()
    {
        if (File.Exists(_ruta))
        {
            File.Delete(_ruta);
        }
    }

    public static byte[] Zip(IDictionary<string, byte[]> entradas)
    {
        using var ms = new MemoryStream();
        using (var z = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (n, c) in entradas)
            {
                using var s = z.CreateEntry(n, CompressionLevel.Optimal).Open();
                s.Write(c);
            }
        }

        return ms.ToArray();
    }

    public static Dictionary<string, byte[]> XlsxMinimo() => new()
    {
        ["[Content_Types].xml"] = "<Types/>"u8.ToArray(),
        ["xl/workbook.xml"] = "<workbook/>"u8.ToArray(),
    };

    /// <summary>CFB minimo valido (sectores de 512): FAT + directorio con los nombres dados.</summary>
    public static byte[] Ole2(params (string Nombre, byte Tipo)[] entradas)
    {
        var b = new byte[512 * 3];
        new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 }.CopyTo(b, 0);
        BitConverter.GetBytes((ushort)0xFFFE).CopyTo(b, 0x1C);
        BitConverter.GetBytes((ushort)9).CopyTo(b, 0x1E);
        BitConverter.GetBytes((ushort)6).CopyTo(b, 0x20);
        BitConverter.GetBytes(1u).CopyTo(b, 0x2C);   // 1 sector FAT
        BitConverter.GetBytes(1u).CopyTo(b, 0x30);   // directorio en sector 1
        for (var i = 0; i < 109; i++)
        {
            BitConverter.GetBytes(i == 0 ? 0u : 0xFFFFFFFFu).CopyTo(b, 0x4C + i * 4);
        }

        BitConverter.GetBytes(0xFFFFFFFDu).CopyTo(b, 512);       // FAT[0] = sector FAT
        BitConverter.GetBytes(0xFFFFFFFEu).CopyTo(b, 512 + 4);   // FAT[1] = fin de cadena (directorio)
        for (var i = 2; i < 128; i++)
        {
            BitConverter.GetBytes(0xFFFFFFFFu).CopyTo(b, 512 + i * 4);
        }

        var todas = new List<(string, byte)> { ("Root Entry", 5) };
        todas.AddRange(entradas);
        for (var i = 0; i < todas.Count && i < 4; i++)
        {
            var o = 1024 + i * 128;
            var nombre = Encoding.Unicode.GetBytes(todas[i].Item1);
            nombre.CopyTo(b, o);
            BitConverter.GetBytes((ushort)(nombre.Length + 2)).CopyTo(b, o + 0x40);
            b[o + 0x42] = todas[i].Item2;
        }

        return b;
    }
}
