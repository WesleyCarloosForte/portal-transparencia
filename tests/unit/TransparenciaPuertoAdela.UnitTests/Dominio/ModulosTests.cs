using TransparenciaPuertoAdela.Domain.Comunes;
using TransparenciaPuertoAdela.Domain.Modulos;

namespace TransparenciaPuertoAdela.UnitTests.Dominio;

public class ModulosTests
{
    [Theory]
    [InlineData("Nóminas de Funcionarios", "nominas-de-funcionarios")]
    [InlineData("  Año 2026 / Resoluciones  ", "ano-2026-resoluciones")]
    [InlineData("###", "")]
    [InlineData(null, "")]
    public void Slugs_normalizan_sin_acentos(string? texto, string esperado)
    {
        Assert.Equal(esperado, Slugs.Normalizar(texto));
    }

    [Theory]
    [InlineData("nominas", true)]
    [InlineData("nominas-2026", true)]
    [InlineData("Nominas", false)]
    [InlineData("-nominas", false)]
    [InlineData("nominas--x", false)]
    [InlineData("", false)]
    public void Slugs_validos(string slug, bool valido) => Assert.Equal(valido, Slugs.EsValido(slug));

    [Fact]
    public void Slug_de_ficha_es_estable_y_termina_en_8_hex_del_id()
    {
        var id = Guid.Parse("abcdef12-0000-0000-0000-000000000000");
        Assert.Equal("nomina-marzo-abcdef12", Slugs.ParaFicha("Nómina Marzo", id));
        Assert.Equal("abcdef12", Slugs.ParaFicha("###", id));
    }

    [Fact]
    public void Crear_genera_slug_desde_el_nombre_si_no_se_da()
    {
        var m = Modulo.Crear(null, null, "Rendición de cuentas", null, 1, true, Datos.Ana.Id, Datos.Ahora);
        Assert.True(m.EsOk);
        Assert.Equal("rendicion-de-cuentas", m.Valor!.Slug);
        Assert.Equal(1, m.Valor.TokenConcurrencia);
    }

    [Fact]
    public void Crear_sin_nombre_ni_slug_valido_es_validacion()
    {
        var m = Modulo.Crear(null, "MAL SLUG", " ", null, 1, true, Datos.Ana.Id, Datos.Ahora);
        Assert.Equal(CodigoError.Validacion, m.Error!.Codigo);
        Assert.Contains("slug", m.Error.Campos!.Keys);
        Assert.Contains("nombre", m.Error.Campos.Keys);
    }

    [Fact]
    public void Actualizar_con_token_viejo_es_conflicto_y_con_token_vigente_incrementa()
    {
        var m = Datos.ModuloActivo();
        var viejo = m.Actualizar(null, "nuevo", "Nuevo", null, 2, true, versionEsperada: 99, padreCreariaCiclo: false);
        Assert.Equal(CodigoError.VersionDesactualizada, viejo.Error!.Codigo);

        var ok = m.Actualizar(null, "nuevo", "Nuevo", null, 2, false, m.TokenConcurrencia, false);
        Assert.True(ok.EsOk);
        Assert.Equal(2, m.TokenConcurrencia);
        Assert.False(m.Visible);
    }

    [Fact]
    public void Actualizar_con_ciclo_es_conflicto()
    {
        var m = Datos.ModuloActivo();
        var r = m.Actualizar(Guid.NewGuid(), m.Slug, m.Nombre, null, 1, true, m.TokenConcurrencia, padreCreariaCiclo: true);
        Assert.Equal(CodigoError.CicloModulos, r.Error!.Codigo);
        Assert.Equal(1, m.TokenConcurrencia);
    }

    [Fact]
    public void Archivar_registra_baja_logica_y_no_se_repite()
    {
        var m = Datos.ModuloActivo();
        var r = m.Archivar(m.TokenConcurrencia, Datos.Beto.Id, Datos.Ahora, "ya no aplica");
        Assert.True(r.EsOk);
        Assert.False(m.Activo);
        Assert.Equal(Datos.Beto.Id, m.BajaPor);
        Assert.Equal(Datos.Ahora, m.BajaEnUtc);
        Assert.Equal("ya no aplica", m.BajaMotivo);
        Assert.Equal(CodigoError.YaArchivado, m.Archivar(m.TokenConcurrencia, Datos.Beto.Id, Datos.Ahora, null).Error!.Codigo);
        Assert.Equal(CodigoError.YaArchivado,
            m.Actualizar(null, "x", "X", null, 1, true, m.TokenConcurrencia, false).Error!.Codigo);
    }

    [Fact]
    public void Ciclos_detecta_propio_padre_descendiente_y_acepta_arboles_validos()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var c = Guid.NewGuid();
        // c -> b -> a (a es raiz)
        var padres = new Dictionary<Guid, Guid?> { [a] = null, [b] = a, [c] = b };

        Assert.True(CiclosModulos.CreariaCiclo(a, a, padres));      // su propio padre
        Assert.True(CiclosModulos.CreariaCiclo(a, c, padres));      // un descendiente como padre
        Assert.True(CiclosModulos.CreariaCiclo(a, b, padres));
        Assert.False(CiclosModulos.CreariaCiclo(c, a, padres));     // subir un nivel
        Assert.False(CiclosModulos.CreariaCiclo(b, null, padres));  // volverse raiz
        Assert.False(CiclosModulos.CreariaCiclo(Guid.NewGuid(), c, padres)); // modulo nuevo bajo c
    }

    [Fact]
    public void Ciclos_no_se_cuelga_si_los_datos_ya_tienen_un_ciclo()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        var padres = new Dictionary<Guid, Guid?> { [a] = b, [b] = a };
        Assert.True(CiclosModulos.CreariaCiclo(Guid.NewGuid(), a, padres));
    }
}
