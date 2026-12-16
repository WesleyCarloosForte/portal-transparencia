using TransparenciaPuertoAdela.Domain.Comunes;
using TransparenciaPuertoAdela.Domain.Publicaciones;

namespace TransparenciaPuertoAdela.UnitTests.Dominio;

public class PublicacionTests
{
    private static readonly ActorPublicacion Ana = Datos.Ana;
    private static readonly DateTimeOffset Ahora = Datos.Ahora;

    [Fact]
    public void Crear_deja_borrador_version_1_con_revision_creada_y_snapshot()
    {
        var p = Datos.NuevaFicha();
        Assert.Equal(EstadoPublicacion.Draft, p.Estado);
        Assert.Equal(1, p.VersionActual);
        Assert.Null(p.VersionPublicada);
        var r = Assert.Single(p.RevisionesPendientes);
        Assert.Equal(EventosRevision.Creada, r.Evento);
        Assert.Null(r.EstadoAnterior);
        var snap = SnapshotPublicacion.Desde(r.Snapshot!);
        Assert.Equal("Nomina de prueba marzo", snap.Titulo);
        Assert.Single(snap.Archivos);
        Assert.StartsWith("nomina-de-prueba-marzo-", p.SlugId);
    }

    [Fact]
    public void El_mismo_usuario_crea_envia_aprueba_y_publica_sin_error()
    {
        var p = Datos.Publicada(Ana);
        Assert.Equal(EstadoPublicacion.Published, p.Estado);
        Assert.Equal(1, p.VersionPublicada);
        Assert.Equal(Ana.Id, p.CreadoPor);
        Assert.Equal(Ana.Id, p.EnviadoPor);
        Assert.Equal(Ana.Id, p.AprobadoPor);
        Assert.Equal(Ana.Id, p.PublicadoPor);
        Assert.Equal(
            [EventosRevision.Creada, EventosRevision.Enviada, EventosRevision.Aprobada, EventosRevision.Publicada],
            p.RevisionesPendientes.Select(r => r.Evento).ToArray());
    }

    [Fact]
    public void Publicar_aprobar_y_archivar_sin_motivo_son_validos()
    {
        var p = Datos.NuevaFicha();
        Assert.True(p.EnviarRevision(p.TokenConcurrencia, Ana, Ahora, null).EsOk);
        Assert.True(p.Aprobar(p.TokenConcurrencia, Ana, Ahora, null).EsOk);
        Assert.True(p.Publicar(p.TokenConcurrencia, Ana, Ahora, null).EsOk);
        Assert.True(p.Archivar(p.TokenConcurrencia, Ana, Ahora, null).EsOk);
    }

    [Fact]
    public void Rechazar_sin_motivo_es_valido_y_con_motivo_lo_registra()
    {
        var p = Datos.NuevaFicha();
        p.EnviarRevision(p.TokenConcurrencia, Ana, Ahora);
        Assert.True(p.Rechazar(p.TokenConcurrencia, Ana, Ahora).EsOk);
        Assert.Null(p.RevisionesPendientes.Last().Motivo);

        var q = Datos.NuevaFicha();
        q.EnviarRevision(q.TokenConcurrencia, Ana, Ahora);
        q.Rechazar(q.TokenConcurrencia, Ana, Ahora, "  falta una columna ");
        Assert.Equal("falta una columna", q.RevisionesPendientes.Last().Motivo);
    }

    [Fact]
    public void Version_esperada_distinta_es_conflicto_y_no_cambia_nada()
    {
        var p = Datos.NuevaFicha();
        var token = p.TokenConcurrencia;
        var r = p.EnviarRevision(token + 5, Ana, Ahora);
        Assert.Equal(CodigoError.VersionDesactualizada, r.Error!.Codigo);
        Assert.Equal(EstadoPublicacion.Draft, p.Estado);
        Assert.Equal(token, p.TokenConcurrencia);
    }

    [Fact]
    public void Cada_cambio_incrementa_el_token()
    {
        var p = Datos.NuevaFicha();
        var t0 = p.TokenConcurrencia;
        p.EnviarRevision(t0, Ana, Ahora);
        Assert.Equal(t0 + 1, p.TokenConcurrencia);
        // Con el token viejo ya no se puede actuar.
        Assert.Equal(CodigoError.VersionDesactualizada, p.Aprobar(t0, Ana, Ahora).Error!.Codigo);
    }

    [Fact]
    public void Transicion_invalida_no_cambia_el_estado_ni_el_token_ni_agrega_revisiones()
    {
        var p = Datos.NuevaFicha();
        var n = p.RevisionesPendientes.Count;
        var token = p.TokenConcurrencia;
        var r = p.Publicar(token, Ana, Ahora);
        Assert.Equal(CodigoError.TransicionInvalida, r.Error!.Codigo);
        Assert.Equal(EstadoPublicacion.Draft, p.Estado);
        Assert.Equal(token, p.TokenConcurrencia);
        Assert.Equal(n, p.RevisionesPendientes.Count);
    }

    [Fact]
    public void Editar_borrador_no_incrementa_version_y_registra_editada()
    {
        var p = Datos.NuevaFicha();
        var r = p.Editar(Datos.Ficha("Otro titulo"), [], [], p.TokenConcurrencia, Datos.Beto, Ahora);
        Assert.True(r.EsOk);
        Assert.Equal(1, p.VersionActual);
        Assert.Equal("Otro titulo", p.Titulo);
        Assert.Equal(Datos.Beto.Id, p.EditadoPor);
        Assert.Equal(EventosRevision.Editada, p.RevisionesPendientes.Last().Evento);
        Assert.Empty(p.Modulos);
        Assert.Empty(p.Archivos);
    }

    [Fact]
    public void Editar_rechazada_vuelve_a_borrador_e_incrementa_version()
    {
        var p = Datos.NuevaFicha();
        p.EnviarRevision(p.TokenConcurrencia, Ana, Ahora);
        p.Rechazar(p.TokenConcurrencia, Ana, Ahora, "corregir");
        var r = p.Editar(Datos.Ficha(), [], [], p.TokenConcurrencia, Ana, Ahora);
        Assert.True(r.EsOk);
        Assert.Equal(EstadoPublicacion.Draft, p.Estado);
        Assert.Equal(2, p.VersionActual);
        Assert.Equal(EventosRevision.NuevaVersion, p.RevisionesPendientes.Last().Evento);
        Assert.Equal(2, p.RevisionesPendientes.Last().Version);
    }

    [Fact]
    public void Editar_fuera_de_borrador_o_rechazada_es_conflicto()
    {
        var p = Datos.NuevaFicha();
        p.EnviarRevision(p.TokenConcurrencia, Ana, Ahora);
        Assert.Equal(CodigoError.TransicionInvalida,
            p.Editar(Datos.Ficha(), [], [], p.TokenConcurrencia, Ana, Ahora).Error!.Codigo);
        p.Aprobar(p.TokenConcurrencia, Ana, Ahora);
        Assert.Equal(CodigoError.TransicionInvalida,
            p.Editar(Datos.Ficha(), [], [], p.TokenConcurrencia, Ana, Ahora).Error!.Codigo);
    }

    [Fact]
    public void Nueva_version_solo_desde_publicada_y_no_cambia_la_version_publicada()
    {
        var p = Datos.Publicada();
        var r = p.NuevaVersion(p.TokenConcurrencia, Ana, Ahora);
        Assert.True(r.EsOk);
        Assert.Equal(EstadoPublicacion.Draft, p.Estado);
        Assert.Equal(2, p.VersionActual);
        Assert.Equal(1, p.VersionPublicada);

        // Con trabajo abierto no se puede abrir otra.
        Assert.Equal(CodigoError.TrabajoAbierto, p.NuevaVersion(p.TokenConcurrencia, Ana, Ahora).Error!.Codigo);
    }

    [Fact]
    public void Corregir_una_publicada_no_toca_la_version_publicada_hasta_publicar()
    {
        var p = Datos.Publicada();
        p.NuevaVersion(p.TokenConcurrencia, Ana, Ahora);
        p.Editar(Datos.Ficha("Titulo corregido"), [Datos.ModuloActivo()], [], p.TokenConcurrencia, Ana, Ahora);
        Assert.Equal(1, p.VersionPublicada);
        Assert.Equal(2, p.VersionActual);
        Assert.Equal("Titulo corregido", p.Titulo);
    }

    [Fact]
    public void Publicar_una_segunda_version_marca_la_anterior_como_reemplazada()
    {
        var p = Datos.Publicada();
        p.LimpiarPendientes();
        p.NuevaVersion(p.TokenConcurrencia, Ana, Ahora);
        p.EnviarRevision(p.TokenConcurrencia, Ana, Ahora);
        p.Aprobar(p.TokenConcurrencia, Ana, Ahora);
        p.Publicar(p.TokenConcurrencia, Ana, Ahora);
        Assert.Equal(2, p.VersionPublicada);
        var reemplazada = p.RevisionesPendientes.Single(r => r.Evento == EventosRevision.Reemplazada);
        Assert.Equal(1, reemplazada.Version);
        Assert.Null(reemplazada.Snapshot); // la persistencia lo completa con el de la revision publicada v1
        var publicada = p.RevisionesPendientes.Single(r => r.Evento == EventosRevision.Publicada);
        Assert.Equal(2, publicada.Version);
    }

    [Fact]
    public void Archivar_conserva_version_publicada_desactiva_y_es_terminal()
    {
        var p = Datos.Publicada();
        var r = p.Archivar(p.TokenConcurrencia, Datos.Beto, Ahora, "retiro por prueba");
        Assert.True(r.EsOk);
        Assert.False(p.Activo);
        Assert.Equal(1, p.VersionPublicada);
        Assert.Equal(Datos.Beto.Id, p.ArchivadoPor);
        Assert.Equal("retiro por prueba", p.ArchivadoMotivo);
        Assert.Equal(CodigoError.EstadoTerminal, p.NuevaVersion(p.TokenConcurrencia, Ana, Ahora).Error!.Codigo);
        Assert.Equal(CodigoError.EstadoTerminal,
            p.Editar(Datos.Ficha(), [], [], p.TokenConcurrencia, Ana, Ahora).Error!.Codigo);
    }

    [Fact]
    public void Motivo_demasiado_largo_es_validacion()
    {
        var p = Datos.NuevaFicha();
        var r = p.EnviarRevision(p.TokenConcurrencia, Ana, Ahora, new string('x', Publicacion.MotivoMaximo + 1));
        Assert.Equal(CodigoError.Validacion, r.Error!.Codigo);
        Assert.Equal(EstadoPublicacion.Draft, p.Estado);
    }

    [Fact]
    public void El_snapshot_publico_no_contiene_actores()
    {
        var p = Datos.Publicada();
        var json = p.RevisionesPendientes.Single(r => r.Evento == EventosRevision.Publicada).Snapshot!;
        Assert.DoesNotContain("prueba.invalid", json);
        Assert.DoesNotContain(Ana.Id.ToString(), json);
    }

    [Fact]
    public void Titulo_obligatorio_y_modulos_o_archivos_repetidos_son_validacion()
    {
        var sinTitulo = Publicacion.Crear(Datos.Ficha(titulo: " "), [], [], Ana, Ahora);
        Assert.Equal(CodigoError.Validacion, sinTitulo.Error!.Codigo);
        Assert.Contains("titulo", sinTitulo.Error.Campos!.Keys);

        var m = Datos.ModuloActivo();
        var repetidos = Publicacion.Crear(Datos.Ficha(), [m, m], [], Ana, Ahora);
        Assert.Contains("modulosIds", repetidos.Error!.Campos!.Keys);

        var a = Datos.ArchivoCsv();
        var archivosRepetidos = Publicacion.Crear(Datos.Ficha(), [], [new(a, 1, null), new(a, 2, null)], Ana, Ahora);
        Assert.Contains("archivos", archivosRepetidos.Error!.Campos!.Keys);
    }

    [Fact]
    public void No_se_vincula_un_modulo_archivado()
    {
        var m = Datos.ModuloActivo();
        m.Archivar(m.TokenConcurrencia, Ana.Id, Ahora, null);
        var r = Publicacion.Crear(Datos.Ficha(), [m], [], Ana, Ahora);
        Assert.Contains("modulosIds", r.Error!.Campos!.Keys);
    }

    [Fact]
    public void Periodo_nulo_es_valido_y_no_se_infiere_el_anio_de_la_fecha()
    {
        var r = Publicacion.Crear(Datos.Ficha(tipo: null, anio: null, numero: null), [], [], Ana, Ahora);
        Assert.True(r.EsOk);
        Assert.Null(r.Valor!.AnioPeriodo);
        Assert.Null(r.Valor.NumeroPeriodo);
        Assert.NotNull(r.Valor.FechaDocumento);
    }
}
