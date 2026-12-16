using TransparenciaPuertoAdela.Contracts.Archivos;

namespace TransparenciaPuertoAdela.Domain.Archivos.Csv;

/// <summary>Vista previa: encabezado y primeras filas; solo advierte de celdas con formula. No marca columnas ni altera datos.</summary>
public static class GeneradorVistaPreviaCsv
{
    public const int FilasMaximas = 20;

    public static VistaPreviaCsvDto Generar(Guid archivoId, byte[] contenido, string codificacion)
    {
        var texto = ValidadorCsv.Decodificar(contenido, codificacion);
        char elegido = ';';
        var mejor = 0;
        foreach (var sep in ValidadorCsv.Separadores)
        {
            try
            {
                using var l = new StringReader(texto);
                var primera = LectorCsv.Filas(l, sep).FirstOrDefault();
                if (primera is not null && primera.Count > mejor)
                {
                    mejor = primera.Count;
                    elegido = sep;
                }
            }
            catch (FormatException)
            {
            }
        }

        var encabezado = new List<string>();
        var filas = new List<IReadOnlyList<string>>();
        var formulas = 0;
        var i = 0;
        using var lector = new StringReader(texto);
        foreach (var celdas in LectorCsv.Filas(lector, elegido))
        {
            formulas += celdas.Count(LectorCsv.EsFormula);
            if (i == 0)
            {
                encabezado = celdas;
            }
            else if (filas.Count < FilasMaximas)
            {
                filas.Add(celdas);
            }

            i++;
        }

        return new VistaPreviaCsvDto(archivoId, codificacion, elegido.ToString(), encabezado, filas, formulas > 0, formulas);
    }
}
