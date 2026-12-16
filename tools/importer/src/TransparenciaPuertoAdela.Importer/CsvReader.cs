using System.Text;

namespace TransparenciaPuertoAdela.Importer;

/// <summary>Lector CSV mínimo RFC 4180 (comillas, comillas escapadas, saltos de línea dentro de campos, BOM).</summary>
public static class CsvReader
{
    public static List<List<string>> Parse(string text)
    {
        if (text.Length > 0 && text[0] == '﻿') text = text[1..];
        var rows = new List<List<string>>();
        var row = new List<string>();
        var sb = new StringBuilder();
        var inQuotes = false;
        var any = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"') { sb.Append('"'); i++; }
                    else inQuotes = false;
                }
                else sb.Append(c);
                continue;
            }
            switch (c)
            {
                case '"': inQuotes = true; any = true; break;
                case ',': row.Add(sb.ToString()); sb.Clear(); any = true; break;
                case '\r': break;
                case '\n':
                    if (any || sb.Length > 0) { row.Add(sb.ToString()); rows.Add(row); }
                    row = new List<string>(); sb.Clear(); any = false; break;
                default: sb.Append(c); any = true; break;
            }
        }
        if (any || sb.Length > 0) { row.Add(sb.ToString()); rows.Add(row); }
        return rows;
    }

    /// <summary>Convierte filas en diccionarios usando la primera fila como encabezado.</summary>
    public static List<Dictionary<string, string>> ParseWithHeader(string text)
    {
        var rows = Parse(text);
        if (rows.Count == 0) return [];
        var header = rows[0];
        return rows.Skip(1).Select(r =>
        {
            var d = new Dictionary<string, string>(StringComparer.Ordinal);
            for (var i = 0; i < header.Count; i++) d[header[i]] = i < r.Count ? r[i] : "";
            return d;
        }).ToList();
    }
}
