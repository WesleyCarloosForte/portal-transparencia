using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace TransparenciaPuertoAdela.Domain.Comunes;

/// <summary>Slugs ASCII en minusculas separados por guion.</summary>
public static partial class Slugs
{
    public const int LongitudMaxima = 100;

    /// <summary>Convierte un texto libre en slug (sin acentos). Devuelve vacio si no queda ningun caracter util.</summary>
    public static string Normalizar(string? texto, int maximo = LongitudMaxima)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return string.Empty;
        }

        var descompuesto = texto.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(descompuesto.Length);
        foreach (var c in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(char.ToLowerInvariant(c));
            }
        }

        var limpio = NoPermitidos().Replace(sb.ToString(), "-").Trim('-');
        if (limpio.Length > maximo)
        {
            limpio = limpio[..maximo].TrimEnd('-');
        }

        return limpio;
    }

    public static bool EsValido(string? slug) =>
        !string.IsNullOrEmpty(slug) && slug.Length <= LongitudMaxima && FormaValida().IsMatch(slug);

    /// <summary>Slug estable de una ficha: titulo normalizado + 8 hex del id (sin colisiones practicas).</summary>
    public static string ParaFicha(string titulo, Guid id)
    {
        var sufijo = id.ToString("N")[..8];
        var baseSlug = Normalizar(titulo, 80);
        return baseSlug.Length == 0 ? sufijo : $"{baseSlug}-{sufijo}";
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NoPermitidos();

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex FormaValida();
}
