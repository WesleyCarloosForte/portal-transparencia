using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Domain.Casos;
using TransparenciaPuertoAdela.Domain.Comandos;
using TransparenciaPuertoAdela.Domain.Publicaciones;

namespace TransparenciaPuertoAdela.UnitTests.Dominio;

public class TransicionPublicacionHandlerTests
{
    private static readonly ContextoSolicitud Contexto = new("127.0.0.1", "TestRunner");

    [Fact]
    public async Task Publicacion_inicial_v1_emite_publicacion_publicada_y_no_reemplazada()
    {
        var p = Datos.NuevaFicha();
        Assert.True(p.EnviarRevision(p.TokenConcurrencia, Datos.Ana, Datos.Ahora).EsOk);
        Assert.True(p.Aprobar(p.TokenConcurrencia, Datos.Ana, Datos.Ahora).EsOk);
        p.LimpiarPendientes();

        var repo = new PublicacionRepositorioEspia(p);
        var handler = new TransicionPublicacionHandler(repo, TimeProvider.System);
        var cmd = new TransicionPublicacionCommand(
            Datos.Ana.Id, Datos.Ana.Email ?? string.Empty, false, Contexto,
            p.Id, AccionPublicacion.Publicar, p.TokenConcurrencia, null);

        await handler.HandleAsync(cmd);

        Assert.True(cmd.Resultado!.EsOk);
        Assert.Equal(1, repo.TotalGuardados);
        var evento = Assert.Single(repo.AuditoriasGuardadas);
        Assert.Equal(AccionesAuditoria.PublicacionPublicada, evento.Accion);
        Assert.DoesNotContain(repo.AuditoriasGuardadas, e => e.Accion == AccionesAuditoria.PublicacionReemplazada);
    }

    [Fact]
    public async Task Publicar_v2_reemplazando_v1_emite_publicada_y_reemplazada_en_la_misma_transaccion()
    {
        var p = Datos.Publicada();
        Assert.True(p.NuevaVersion(p.TokenConcurrencia, Datos.Ana, Datos.Ahora).EsOk);
        Assert.True(p.EnviarRevision(p.TokenConcurrencia, Datos.Ana, Datos.Ahora).EsOk);
        Assert.True(p.Aprobar(p.TokenConcurrencia, Datos.Ana, Datos.Ahora).EsOk);
        p.LimpiarPendientes();

        var repo = new PublicacionRepositorioEspia(p);
        var handler = new TransicionPublicacionHandler(repo, TimeProvider.System);
        var cmd = new TransicionPublicacionCommand(
            Datos.Ana.Id, Datos.Ana.Email ?? string.Empty, false, Contexto,
            p.Id, AccionPublicacion.Publicar, p.TokenConcurrencia, null);

        await handler.HandleAsync(cmd);

        Assert.True(cmd.Resultado!.EsOk);
        Assert.Equal(1, repo.TotalGuardados);
        Assert.Equal(2, repo.AuditoriasGuardadas.Count);

        var publicada = Assert.Single(repo.AuditoriasGuardadas, e => e.Accion == AccionesAuditoria.PublicacionPublicada);
        Assert.Equal("publicaciones", publicada.Entidad);
        Assert.Equal(p.Id.ToString(), publicada.EntidadId);

        var reemplazada = Assert.Single(repo.AuditoriasGuardadas, e => e.Accion == AccionesAuditoria.PublicacionReemplazada);
        Assert.Equal("publicaciones", reemplazada.Entidad);
        Assert.Equal(p.Id.ToString(), reemplazada.EntidadId);
        Assert.Equal("version=1; reemplazada_por=2", reemplazada.Detalle);
        Assert.Equal(Datos.Ana.Id, reemplazada.ActorId);
        Assert.Equal(Datos.Ana.Email, reemplazada.ActorEmail);
        Assert.Equal(ResultadoAuditoria.Ok, reemplazada.Resultado);
    }

    [Fact]
    public async Task Otras_transiciones_con_version_publicada_previa_no_emiten_reemplazada()
    {
        var p = Datos.Publicada();
        p.LimpiarPendientes();

        var repo = new PublicacionRepositorioEspia(p);
        var handler = new TransicionPublicacionHandler(repo, TimeProvider.System);
        var cmd = new TransicionPublicacionCommand(
            Datos.Ana.Id, Datos.Ana.Email ?? string.Empty, false, Contexto,
            p.Id, AccionPublicacion.NuevaVersion, p.TokenConcurrencia, null);

        await handler.HandleAsync(cmd);

        Assert.True(cmd.Resultado!.EsOk);
        Assert.Equal(1, repo.TotalGuardados);
        var evento = Assert.Single(repo.AuditoriasGuardadas);
        Assert.Equal(AccionesAuditoria.PublicacionNuevaVersion, evento.Accion);
    }
}
