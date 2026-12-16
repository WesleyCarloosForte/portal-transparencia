namespace TransparenciaPuertoAdela.Domain.Archivos.Csv;

/// <summary>Lector CSV (RFC 4180 basico: comillas dobles, saltos dentro de comillas). No altera el contenido.</summary>
public static class LectorCsv
{
    /// <summary>Filas no vacias. Lanza <see cref="FormatException"/> si una comilla queda sin cerrar.</summary>
    public static IEnumerable<List<string>> Filas(TextReader lector, char separador)
    {
        var fila = new List<string>();
        var celda = new System.Text.StringBuilder();
        var entreComillas = false;
        var hayContenido = false;
        int c;
        while ((c = lector.Read()) != -1)
        {
            var ch = (char)c;
            if (entreComillas)
            {
                if (ch == '"')
                {
                    if (lector.Peek() == '"')
                    {
                        lector.Read();
                        celda.Append('"');
                    }
                    else
                    {
                        entreComillas = false;
                    }
                }
                else
                {
                    celda.Append(ch);
                }

                continue;
            }

            if (ch == '"' && celda.Length == 0)
            {
                entreComillas = true;
                hayContenido = true;
            }
            else if (ch == separador)
            {
                fila.Add(celda.ToString());
                celda.Clear();
                hayContenido = true;
            }
            else if (ch is '\r' or '\n')
            {
                if (ch == '\r' && lector.Peek() == '\n')
                {
                    lector.Read();
                }

                if (hayContenido || celda.Length > 0)
                {
                    fila.Add(celda.ToString());
                    yield return fila;
                }

                fila = [];
                celda.Clear();
                hayContenido = false;
            }
            else
            {
                celda.Append(ch);
                hayContenido = true;
            }
        }

        if (entreComillas)
        {
            throw new FormatException("Comilla sin cerrar.");
        }

        if (hayContenido || celda.Length > 0)
        {
            fila.Add(celda.ToString());
            yield return fila;
        }
    }

    /// <summary>Una celda es "formula" si empieza con = + - @ TAB o CR (excepto numeros simples como -5 o +3,2).</summary>
    public static bool EsFormula(string celda)
    {
        if (celda.Length == 0)
        {
            return false;
        }

        var c = celda[0];
        if (c is not ('=' or '+' or '-' or '@' or '\t' or '\r'))
        {
            return false;
        }

        if (c is '+' or '-' && celda.Length > 1 && celda[1..].All(x => char.IsAsciiDigit(x) || x is '.' or ','))
        {
            return false;
        }

        return true;
    }
}
