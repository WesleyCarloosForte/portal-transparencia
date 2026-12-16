using System.Text;
using TransparenciaPuertoAdela.Domain.Comunes;

namespace TransparenciaPuertoAdela.Domain.Archivos.Csv;

/// <summary>
/// CSV sin firma binaria: texto UTF-8 estricto (con o sin BOM) o Windows-1252 solo confirmado, sin NUL, separador
/// ; o ",", encabezado presente y numero de columnas consistente en todas las filas.
/// </summary>
public static class ValidadorCsv
{
    public static readonly char[] Separadores = [';', ','];

    public static ResultadoDominio<ResultadoValidacionCsv> Validar(
        string ruta, string? codificacionSolicitada, bool confirmarCodificacion, string? separadorSolicitado)
    {
        var bytes = File.ReadAllBytes(ruta);
        if (Array.IndexOf(bytes, (byte)0) >= 0)
        {
            return Falla("archivo", "El CSV contiene bytes NUL; no es texto valido.");
        }

        var tieneBom = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF;
        string codificacion;
        Encoding enc;
        if (string.Equals(codificacionSolicitada, Codificaciones.Windows1252, StringComparison.OrdinalIgnoreCase))
        {
            if (!confirmarCodificacion)
            {
                return Falla("confirmarCodificacion", "Windows-1252 requiere confirmacion explicita (confirmarCodificacion=true).",
                CodigoError.CodificacionNoConfirmada);
            }

            if (tieneBom)
            {
                return Falla("codificacion", "El archivo tiene BOM UTF-8; no puede declararse Windows-1252.");
            }

            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            enc = Encoding.GetEncoding(1252);
            codificacion = Codificaciones.Windows1252;
        }
        else if (codificacionSolicitada is not null && !Codificaciones.Todas.Contains(codificacionSolicitada.ToLowerInvariant()))
        {
            return Falla("codificacion", "Codificacion no admitida.");
        }
        else
        {
            enc = new UTF8Encoding(false, true);
            codificacion = tieneBom ? Codificaciones.Utf8Bom : Codificaciones.Utf8;
        }

        string texto;
        try
        {
            texto = enc.GetString(bytes, tieneBom ? 3 : 0, bytes.Length - (tieneBom ? 3 : 0));
        }
        catch (DecoderFallbackException)
        {
            return Falla("codificacion",
                "El CSV no es UTF-8 valido. Si esta en Windows-1252, reenviar con codificacion=windows-1252 y confirmarCodificacion=true.",
                CodigoError.CodificacionNoConfirmada);
        }

        char[] candidatos;
        if (separadorSolicitado is not null)
        {
            if (separadorSolicitado is not (";" or ","))
            {
                return Falla("separador", "El separador debe ser ; o ,.");
            }

            candidatos = [separadorSolicitado[0]];
        }
        else
        {
            candidatos = Separadores;
        }

        var validos = new List<(char Sep, int Columnas)>();
        string? ultimoError = null;
        foreach (var sep in candidatos)
        {
            var (columnas, error) = Comprobar(texto, sep);
            if (error is null && (separadorSolicitado is not null || columnas > 1))
            {
                validos.Add((sep, columnas));
            }
            else
            {
                ultimoError = error ?? "No se pudo determinar el separador.";
            }
        }

        if (validos.Count == 0)
        {
            return Falla("archivo", ultimoError ?? "CSV invalido.");
        }

        var elegido = validos.OrderByDescending(v => v.Columnas).First();
        return ResultadoDominio<ResultadoValidacionCsv>.Ok(new ResultadoValidacionCsv(codificacion, elegido.Sep, elegido.Columnas));
    }

    /// <summary>Texto decodificado del CSV ya validado (para la vista previa).</summary>
    public static string Decodificar(byte[] bytes, string codificacion)
    {
        var bom = codificacion == Codificaciones.Utf8Bom ? 3 : 0;
        if (codificacion == Codificaciones.Windows1252)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            return Encoding.GetEncoding(1252).GetString(bytes);
        }

        return new UTF8Encoding(false, false).GetString(bytes, bom, bytes.Length - bom);
    }

    private static (int Columnas, string? Error) Comprobar(string texto, char sep)
    {
        try
        {
            var n = 0;
            var fila = 0;
            using var lector = new StringReader(texto);
            foreach (var celdas in LectorCsv.Filas(lector, sep))
            {
                fila++;
                if (fila == 1)
                {
                    n = celdas.Count;
                    if (celdas.All(string.IsNullOrWhiteSpace))
                    {
                        return (0, "El CSV no tiene encabezado.");
                    }
                }
                else if (celdas.Count != n)
                {
                    return (0, $"La fila {fila} tiene {celdas.Count} columnas y el encabezado {n}.");
                }
            }

            return fila == 0 ? (0, "El CSV esta vacio.") : (n, null);
        }
        catch (FormatException ex)
        {
            return (0, ex.Message);
        }
    }

    private static ResultadoDominio<ResultadoValidacionCsv> Falla(string campo, string mensaje,
        CodigoError codigo = CodigoError.ArchivoInvalido) =>
        ResultadoDominio<ResultadoValidacionCsv>.Falla(codigo, mensaje,
            new Dictionary<string, string[]> { [campo] = [mensaje] });
}
