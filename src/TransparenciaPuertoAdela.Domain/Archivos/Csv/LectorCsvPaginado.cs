using System.Text;
using TransparenciaPuertoAdela.Contracts.Archivos;

namespace TransparenciaPuertoAdela.Domain.Archivos.Csv;

/// <summary>
/// Pagina un CSV ya validado leyendolo en streaming (nunca carga el archivo completo): el separador se detecta con la
/// misma regla de la vista previa de administracion y cada pagina recorre el flujo una sola vez para contar el total.
/// </summary>
public static class LectorCsvPaginado
{
    public const int TamanoPaginaMaximo = 200;
    public const int TamanoPaginaPorDefecto = 50;

    /// <summary>
    /// Lee una pagina. Con <paramref name="conocidos"/> (cache) se omite la deteccion del separador y el recorrido completo para
    /// contar: se corta al llenar la pagina. Los topes de celda y columnas se aplican durante la lectura y
    /// <paramref name="ct"/> se comprueba en cada fila.
    /// </summary>
    public static PaginaCsvPublicaDto Leer(Func<Stream?> abrir, Guid archivoId, string codificacion, int pagina, int tamano,
        LimitesVistaCsv? limites = null, MetadatosCsv? conocidos = null, CancellationToken ct = default)
    {
        limites ??= LimitesVistaCsv.PorDefecto;
        var separador = conocidos?.Separador ?? DetectarSeparador(() => Lector(abrir, codificacion), limites, ct);
        var encabezados = new List<string>();
        var filas = new List<IReadOnlyList<string>>();
        var desde = (long)(pagina - 1) * tamano;
        long datos = 0;
        var primera = true;
        using (var lector = Lector(abrir, codificacion))
        {
            foreach (var celdas in LectorCsv.Filas(lector, separador, limites.MaxCaracteresCelda, limites.MaxColumnas))
            {
                ct.ThrowIfCancellationRequested();
                if (primera)
                {
                    encabezados = celdas;
                    primera = false;
                    continue;
                }

                if (datos >= desde && filas.Count < tamano)
                {
                    filas.Add(celdas);
                }

                datos++;
                if (conocidos is not null && filas.Count >= tamano)
                {
                    break;
                }
            }
        }

        var total = conocidos?.TotalFilas ?? datos;
        var paginas = (int)Math.Min(int.MaxValue, (total + tamano - 1) / tamano);
        return new PaginaCsvPublicaDto(archivoId, codificacion, separador.ToString(), encabezados, filas, pagina, tamano, total, paginas);
    }

    /// <summary>Separador con mas columnas en la primera fila (empate: ';'). Lee solo la primera fila por candidato.</summary>
    public static char DetectarSeparador(Func<TextReader> abrir, LimitesVistaCsv? limites = null, CancellationToken ct = default)
    {
        limites ??= LimitesVistaCsv.PorDefecto;
        var elegido = ';';
        var mejor = 0;
        foreach (var sep in ValidadorCsv.Separadores)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                using var l = abrir();
                var primera = LectorCsv.Filas(l, sep, limites.MaxCaracteresCelda, limites.MaxColumnas).FirstOrDefault();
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

        return elegido;
    }

    private static TextReader Lector(Func<Stream?> abrir, string codificacion)
    {
        var flujo = abrir() ?? throw new FileNotFoundException("Archivo no disponible.");
        if (codificacion == Codificaciones.Windows1252)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            return new StreamReader(flujo, Encoding.GetEncoding(1252), detectEncodingFromByteOrderMarks: false);
        }

        if (codificacion == Codificaciones.Utf8Bom)
        {
            flujo.Seek(3, SeekOrigin.Begin);
        }

        // Igual que ValidadorCsv.Decodificar: UTF-8 sin excepcion ante bytes invalidos (ya validado al subir).
        return new StreamReader(flujo, new UTF8Encoding(false, false), detectEncodingFromByteOrderMarks: false);
    }
}
