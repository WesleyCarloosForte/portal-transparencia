using System.Text;
using TransparenciaPuertoAdela.Domain.Archivos.Csv;

namespace TransparenciaPuertoAdela.UnitTests.Dominio;

/// <summary>Topes de la vista tabular publica (celda y columnas), cancelacion y uso de metadatos conocidos (cache).</summary>
public class LectorCsvLimitesTests
{
    private static Func<Stream?> De(string t) => () => new MemoryStream(new UTF8Encoding(false).GetBytes(t));

    [Fact]
    public void Sin_topes_el_lector_no_cambia_celdas_largas_ni_muchas_columnas()
    {
        var larga = new string('a', 50_000);
        var filas = LectorCsv.Filas(new StringReader($"{larga};b\n1;2"), ';').ToList();
        Assert.Equal(larga, filas[0][0]);

        var ancha = string.Join(';', Enumerable.Range(0, 2_000));
        Assert.Equal(2_000, LectorCsv.Filas(new StringReader(ancha), ';').Single().Count);
    }

    [Fact]
    public void Celda_de_mas_de_10000_caracteres_se_recorta_con_puntos_suspensivos_solo_en_la_vista()
    {
        var larga = new string('x', 10_001);
        var enComillas = "\"" + new string('y', 25_000) + "\"";
        var csv = $"A;B;C\n{larga};{enComillas};ok\n";
        var r = LectorCsvPaginado.Leer(De(csv), Guid.Empty, "utf-8", 1, 10);
        Assert.Equal(new string('x', 10_000) + "…", r.Filas[0][0]);
        Assert.Equal(new string('y', 10_000) + "…", r.Filas[0][1]);
        Assert.Equal("ok", r.Filas[0][2]);

        var exacta = new string('z', 10_000);
        var r2 = LectorCsvPaginado.Leer(De($"A\n{exacta}\n"), Guid.Empty, "utf-8", 1, 10);
        Assert.Equal(exacta, r2.Filas[0][0]);
    }

    [Fact]
    public void El_recorte_ocurre_durante_la_lectura_sin_acumular_la_celda_completa()
    {
        var celda = LectorCsv.Filas(new StringReader(new string('q', 5_000_000)), ';', maxCaracteresCelda: 100).Single()[0];
        Assert.Equal(101, celda.Length);
    }

    [Fact]
    public void Mas_de_500_columnas_lanza_el_limite_y_500_exactas_pasan()
    {
        var con500 = string.Join(';', Enumerable.Range(0, 500));
        var con501 = string.Join(';', Enumerable.Range(0, 501));
        Assert.Equal(500, LectorCsvPaginado.Leer(De(con500 + "\n"), Guid.Empty, "utf-8", 1, 10).Encabezados.Count);
        Assert.Throws<LimiteCsvExcedidoException>(() => LectorCsvPaginado.Leer(De(con501 + "\n"), Guid.Empty, "utf-8", 1, 10));
        Assert.Throws<LimiteCsvExcedidoException>(() => LectorCsvPaginado.Leer(De("A;B\n" + con501 + "\n"), Guid.Empty, "utf-8", 1, 10));
    }

    [Fact]
    public void El_tope_de_columnas_se_corta_antes_de_leer_toda_la_fila()
    {
        // Fila de 3 millones de separadores: debe fallar al pasar de 500, no acumular 3 millones de celdas.
        var lector = new StringReader(new string(';', 3_000_000));
        Assert.Throws<LimiteCsvExcedidoException>(() => LectorCsv.Filas(lector, ';', maxColumnas: 500).ToList());
        Assert.True(lector.Read() != -1, "se leyo todo el texto antes de fallar");
    }

    [Fact]
    public void Cancelacion_interrumpe_la_lectura()
    {
        var sb = new StringBuilder("A\n");
        for (var i = 0; i < 1000; i++)
        {
            sb.Append("x\n");
        }

        using var cts = new CancellationTokenSource();
        cts.Cancel();
        Assert.Throws<OperationCanceledException>(() => LectorCsvPaginado.Leer(De(sb.ToString()), Guid.Empty, "utf-8", 1, 10, ct: cts.Token));
    }

    [Fact]
    public void Con_metadatos_conocidos_usa_el_total_guardado_y_corta_al_llenar_la_pagina()
    {
        var sb = new StringBuilder("A;B\n");
        for (var i = 1; i <= 100; i++)
        {
            sb.Append($"{i};x\n");
        }

        var completa = LectorCsvPaginado.Leer(De(sb.ToString()), Guid.Empty, "utf-8", 2, 10);
        var abierturas = 0;
        Func<Stream?> contando = () =>
        {
            abierturas++;
            return De(sb.ToString())();
        };
        var cacheada = LectorCsvPaginado.Leer(contando, Guid.Empty, "utf-8", 2, 10,
            conocidos: new MetadatosCsv(completa.Separador[0], completa.TotalFilas));
        Assert.Equal(1, abierturas);
        Assert.Equal(completa.Filas, cacheada.Filas);
        Assert.Equal(100, cacheada.TotalFilas);
        Assert.Equal(10, cacheada.TotalPaginas);
    }
}
