namespace TransparenciaPuertoAdela.Domain.Archivos.Csv;

/// <summary>Lector CSV (RFC 4180 basico: comillas dobles, saltos dentro de comillas). No altera el contenido.</summary>
public static class LectorCsv
{
    /// <summary>
    /// Filas no vacias. Lanza <see cref="FormatException"/> si una comilla queda sin cerrar. Los topes opcionales se aplican
    /// DURANTE la lectura (no despues): una celda mas larga que <paramref name="maxCaracteresCelda"/> se conserva recortada
    /// con "…" al final (solo en lo devuelto; el original no se toca) y una fila con mas de <paramref name="maxColumnas"/>
    /// columnas lanza <see cref="LimiteCsvExcedidoException"/>. Sin topes el comportamiento es el de siempre.
    /// </summary>
    public static IEnumerable<List<string>> Filas(TextReader lector, char separador,
        int maxCaracteresCelda = int.MaxValue, int maxColumnas = int.MaxValue)
    {
        var fila = new List<string>();
        var celda = new System.Text.StringBuilder();
        var entreComillas = false;
        var hayContenido = false;
        var truncada = false;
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
                else if (celda.Length < maxCaracteresCelda)
                {
                    celda.Append(ch);
                }
                else
                {
                    truncada = true;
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
                if (fila.Count >= maxColumnas)
                {
                    throw new LimiteCsvExcedidoException(maxColumnas);
                }

                fila.Add(celda.ToString() + (truncada ? "…" : string.Empty));
                celda.Clear();
                truncada = false;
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
                    if (fila.Count >= maxColumnas)
                    {
                        throw new LimiteCsvExcedidoException(maxColumnas);
                    }

                    fila.Add(celda.ToString() + (truncada ? "…" : string.Empty));
                    yield return fila;
                }

                fila = [];
                celda.Clear();
                truncada = false;
                hayContenido = false;
            }
            else
            {
                if (celda.Length < maxCaracteresCelda)
                {
                    celda.Append(ch);
                }
                else
                {
                    truncada = true;
                }

                hayContenido = true;
            }
        }

        if (entreComillas)
        {
            throw new FormatException("Comilla sin cerrar.");
        }

        if (hayContenido || celda.Length > 0)
        {
            if (fila.Count >= maxColumnas)
            {
                throw new LimiteCsvExcedidoException(maxColumnas);
            }

            fila.Add(celda.ToString() + (truncada ? "…" : string.Empty));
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
