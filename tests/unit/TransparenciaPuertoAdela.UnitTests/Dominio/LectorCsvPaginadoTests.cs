using System.Text;
using TransparenciaPuertoAdela.Domain.Archivos.Csv;

namespace TransparenciaPuertoAdela.UnitTests.Dominio;

public class LectorCsvPaginadoTests
{
    private static string Csv(int filas)
    {
        var sb = new StringBuilder("NOMBRE;CEDULA;MONTO\n");
        for (var i = 1; i <= filas; i++)
        {
            sb.Append($"Persona {i};{i:N0};{i * 10}\n");
        }

        return sb.ToString();
    }

    private static Func<Stream?> De(byte[] b) => () => new MemoryStream(b);

    [Fact]
    public void Pagina_filas_con_total_y_sin_recortar_columnas()
    {
        var r = LectorCsvPaginado.Leer(De(Encoding.UTF8.GetBytes(Csv(25))), Guid.Empty, "utf-8", 2, 10);
        Assert.Equal(["NOMBRE", "CEDULA", "MONTO"], r.Encabezados);
        Assert.Equal(10, r.Filas.Count);
        Assert.Equal("Persona 11", r.Filas[0][0]);
        Assert.Equal(25, r.TotalFilas);
        Assert.Equal(3, r.TotalPaginas);
        Assert.Equal(";", r.Separador);
        Assert.All(r.Filas, f => Assert.Equal(3, f.Count));

        var ultima = LectorCsvPaginado.Leer(De(Encoding.UTF8.GetBytes(Csv(25))), Guid.Empty, "utf-8", 3, 10);
        Assert.Equal(5, ultima.Filas.Count);
        Assert.Empty(LectorCsvPaginado.Leer(De(Encoding.UTF8.GetBytes(Csv(25))), Guid.Empty, "utf-8", 9, 10).Filas);
    }

    [Fact]
    public void Detecta_coma_bom_y_windows_1252()
    {
        Assert.Equal(",", LectorCsvPaginado.Leer(De("a,b\n1,2\n"u8.ToArray()), Guid.Empty, "utf-8", 1, 5).Separador);

        byte[] bom = [0xEF, 0xBB, 0xBF, .. "Ñandú;x\nMaría;2\n"u8.ToArray()];
        var rb = LectorCsvPaginado.Leer(De(bom), Guid.Empty, "utf-8-bom", 1, 5);
        Assert.Equal("Ñandú", rb.Encabezados[0]);

        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var win = Encoding.GetEncoding(1252).GetBytes("NOMBRE;OBS\nJosé Peña;ñandú\n");
        var rw = LectorCsvPaginado.Leer(De(win), Guid.Empty, "windows-1252", 1, 5);
        Assert.Equal("José Peña", rw.Filas[0][0]);
        Assert.Equal("ñandú", rw.Filas[0][1]);
    }
}
