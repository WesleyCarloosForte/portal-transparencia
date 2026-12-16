using System.Security.Cryptography;

namespace TransparenciaPuertoAdela.IntegrationTests;

/// <summary>TOTP RFC 6238 (SHA1, 6 digitos, 30 s) para simular la app autenticadora.</summary>
public static class Totp
{
    public static string Generar(string claveBase32, DateTimeOffset? ahora = null)
    {
        var clave = DecodificarBase32(claveBase32);
        var paso = (ahora ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds() / 30;
        var contador = BitConverter.GetBytes(paso);
        if (BitConverter.IsLittleEndian)
        {
            Array.Reverse(contador);
        }

        var hash = HMACSHA1.HashData(clave, contador);
        var offset = hash[^1] & 0x0F;
        var binario = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        return (binario % 1_000_000).ToString("D6");
    }

    private static byte[] DecodificarBase32(string texto)
    {
        const string alfabeto = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var salida = new List<byte>();
        var buffer = 0;
        var bits = 0;
        foreach (var c in texto.Replace(" ", string.Empty).TrimEnd('=').ToUpperInvariant())
        {
            buffer = (buffer << 5) | alfabeto.IndexOf(c);
            bits += 5;
            if (bits >= 8)
            {
                bits -= 8;
                salida.Add((byte)((buffer >> bits) & 0xFF));
            }
        }

        return [.. salida];
    }
}
