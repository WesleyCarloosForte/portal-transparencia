using System.Buffers.Binary;

namespace TransparenciaPuertoAdela.Domain.Archivos.Validacion;

/// <summary>MP4 por contenido: la primera caja debe ser <c>ftyp</c> con un tamano coherente con el archivo.</summary>
public static class ValidadorMp4
{
    public static bool TieneFirma(ReadOnlySpan<byte> inicio) =>
        inicio.Length >= 12 && inicio[4..8].SequenceEqual("ftyp"u8);

    public static string? Validar(Stream f)
    {
        var h = new byte[16];
        f.Position = 0;
        var n = f.Read(h, 0, h.Length);
        if (n < 16 || !TieneFirma(h))
        {
            return "El MP4 no empieza con una caja ftyp.";
        }

        var tam = BinaryPrimitives.ReadUInt32BigEndian(h);
        if (tam < 16 || tam > f.Length)
        {
            return "La caja ftyp del MP4 tiene un tamano invalido.";
        }

        return null;
    }
}
