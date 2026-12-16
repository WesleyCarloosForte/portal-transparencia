using TransparenciaPuertoAdela.Domain.Comunes;
using TransparenciaPuertoAdela.Domain.Publicaciones;

namespace TransparenciaPuertoAdela.UnitTests.Dominio;

public class MaquinaEstadosTests
{
    [Theory]
    [InlineData(EstadoPublicacion.Draft, AccionPublicacion.Editar, EstadoPublicacion.Draft, "editada", false)]
    [InlineData(EstadoPublicacion.Rejected, AccionPublicacion.Editar, EstadoPublicacion.Draft, "nueva_version", true)]
    [InlineData(EstadoPublicacion.Published, AccionPublicacion.NuevaVersion, EstadoPublicacion.Draft, "nueva_version", true)]
    [InlineData(EstadoPublicacion.Draft, AccionPublicacion.EnviarRevision, EstadoPublicacion.InReview, "enviada", false)]
    [InlineData(EstadoPublicacion.InReview, AccionPublicacion.Aprobar, EstadoPublicacion.Approved, "aprobada", false)]
    [InlineData(EstadoPublicacion.InReview, AccionPublicacion.Rechazar, EstadoPublicacion.Rejected, "rechazada", false)]
    [InlineData(EstadoPublicacion.Approved, AccionPublicacion.Rechazar, EstadoPublicacion.Rejected, "rechazada", false)]
    [InlineData(EstadoPublicacion.Approved, AccionPublicacion.Publicar, EstadoPublicacion.Published, "publicada", false)]
    public void Transiciones_validas(EstadoPublicacion desde, AccionPublicacion accion, EstadoPublicacion hacia, string evento, bool incrementa)
    {
        var r = MaquinaEstadosPublicacion.Evaluar(desde, accion);
        Assert.True(r.EsOk);
        Assert.Equal(hacia, r.Valor!.Nuevo);
        Assert.Equal(evento, r.Valor.Evento);
        Assert.Equal(incrementa, r.Valor.IncrementaVersion);
    }

    [Theory]
    [InlineData(EstadoPublicacion.Draft)]
    [InlineData(EstadoPublicacion.InReview)]
    [InlineData(EstadoPublicacion.Approved)]
    [InlineData(EstadoPublicacion.Rejected)]
    [InlineData(EstadoPublicacion.Published)]
    public void Archivar_vale_desde_cualquier_estado_no_terminal(EstadoPublicacion desde)
    {
        var r = MaquinaEstadosPublicacion.Evaluar(desde, AccionPublicacion.Archivar);
        Assert.True(r.EsOk);
        Assert.Equal(EstadoPublicacion.Archived, r.Valor!.Nuevo);
    }

    [Fact]
    public void Archivada_es_terminal_para_toda_accion()
    {
        foreach (var accion in Enum.GetValues<AccionPublicacion>())
        {
            var r = MaquinaEstadosPublicacion.Evaluar(EstadoPublicacion.Archived, accion);
            Assert.False(r.EsOk);
            Assert.Equal(CodigoError.EstadoTerminal, r.Error!.Codigo);
        }
    }

    [Fact]
    public void Aprobada_no_vuelve_a_borrador_ni_se_edita()
    {
        var editar = MaquinaEstadosPublicacion.Evaluar(EstadoPublicacion.Approved, AccionPublicacion.Editar);
        Assert.Equal(CodigoError.TransicionInvalida, editar.Error!.Codigo);
        var nueva = MaquinaEstadosPublicacion.Evaluar(EstadoPublicacion.Approved, AccionPublicacion.NuevaVersion);
        Assert.Equal(CodigoError.TrabajoAbierto, nueva.Error!.Codigo);
    }

    [Theory]
    [InlineData(EstadoPublicacion.Draft)]
    [InlineData(EstadoPublicacion.InReview)]
    [InlineData(EstadoPublicacion.Approved)]
    [InlineData(EstadoPublicacion.Rejected)]
    public void Nueva_version_con_trabajo_abierto_es_conflicto(EstadoPublicacion desde)
    {
        var r = MaquinaEstadosPublicacion.Evaluar(desde, AccionPublicacion.NuevaVersion);
        Assert.Equal(CodigoError.TrabajoAbierto, r.Error!.Codigo);
    }

    [Fact]
    public void Matriz_completa_solo_permite_las_transiciones_del_plan()
    {
        var validas = new HashSet<(EstadoPublicacion, AccionPublicacion)>
        {
            (EstadoPublicacion.Draft, AccionPublicacion.Editar),
            (EstadoPublicacion.Rejected, AccionPublicacion.Editar),
            (EstadoPublicacion.Published, AccionPublicacion.NuevaVersion),
            (EstadoPublicacion.Draft, AccionPublicacion.EnviarRevision),
            (EstadoPublicacion.InReview, AccionPublicacion.Aprobar),
            (EstadoPublicacion.InReview, AccionPublicacion.Rechazar),
            (EstadoPublicacion.Approved, AccionPublicacion.Rechazar),
            (EstadoPublicacion.Approved, AccionPublicacion.Publicar),
        };
        foreach (var estado in Enum.GetValues<EstadoPublicacion>())
        {
            foreach (var accion in Enum.GetValues<AccionPublicacion>())
            {
                var esperado = validas.Contains((estado, accion))
                               || (accion == AccionPublicacion.Archivar && estado != EstadoPublicacion.Archived);
                Assert.Equal(esperado, MaquinaEstadosPublicacion.Evaluar(estado, accion).EsOk);
            }
        }
    }

    [Fact]
    public void Textos_de_estado_ida_y_vuelta()
    {
        foreach (var e in Enum.GetValues<EstadoPublicacion>())
        {
            Assert.Equal(e, TextosEstado.Parsear(e.Texto()));
        }

        Assert.Equal("in_review", EstadoPublicacion.InReview.Texto());
        Assert.False(TextosEstado.TryParsear("otro", out _));
    }
}
