using Paramore.Brighter;
using TransparenciaPuertoAdela.Contracts.Publicaciones;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Domain.Comandos;
using TransparenciaPuertoAdela.Domain.Comunes;
using TransparenciaPuertoAdela.Domain.Publicaciones;
using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Domain.Casos;

/// <summary>Una sola transaccion: cambio de estado, revisiones (con snapshot) y auditoria. Sin regla de dos personas ni motivo obligatorio.</summary>
public sealed class TransicionPublicacionHandler(IPublicacionRepositorio publicaciones, TimeProvider reloj)
    : RequestHandlerAsync<TransicionPublicacionCommand>
{
    public override async Task<TransicionPublicacionCommand> HandleAsync(TransicionPublicacionCommand cmd, CancellationToken ct = default)
    {
        cmd.Resultado = await EjecutarAsync(cmd, ct);
        return await base.HandleAsync(cmd, ct);
    }

    private async Task<Resultado<PublicacionDetalleDto>> EjecutarAsync(TransicionPublicacionCommand cmd, CancellationToken ct)
    {
        var p = await publicaciones.ObtenerAsync(cmd.PublicacionId, ct);
        if (p is null || (cmd.SoloPropio && p.CreadoPor != cmd.ActorId))
        {
            return MapeoResultados.NoEncontrado<PublicacionDetalleDto>("Ficha no encontrada.");
        }

        var actor = new ActorPublicacion(cmd.ActorId, cmd.ActorEmail);
        var ahora = reloj.GetUtcNow();
        var anterior = p.VersionPublicada;
        var (r, auditoria) = cmd.Accion switch
        {
            AccionPublicacion.NuevaVersion => (p.NuevaVersion(cmd.VersionEsperada, actor, ahora), AccionesAuditoria.PublicacionNuevaVersion),
            AccionPublicacion.EnviarRevision => (p.EnviarRevision(cmd.VersionEsperada, actor, ahora, cmd.Motivo), AccionesAuditoria.PublicacionEnviada),
            AccionPublicacion.Aprobar => (p.Aprobar(cmd.VersionEsperada, actor, ahora, cmd.Motivo), AccionesAuditoria.PublicacionAprobada),
            AccionPublicacion.Rechazar => (p.Rechazar(cmd.VersionEsperada, actor, ahora, cmd.Motivo), AccionesAuditoria.PublicacionRechazada),
            AccionPublicacion.Publicar => (p.Publicar(cmd.VersionEsperada, actor, ahora, cmd.Motivo), AccionesAuditoria.PublicacionPublicada),
            AccionPublicacion.Archivar => (p.Archivar(cmd.VersionEsperada, actor, ahora, cmd.Motivo), AccionesAuditoria.PublicacionArchivada),
            _ => throw new ArgumentOutOfRangeException(nameof(cmd)),
        };
        if (!r.EsOk)
        {
            return r.Error!.AResultado<PublicacionDetalleDto>();
        }

        var detalle = $"estado={p.Estado.Texto()}; version={p.VersionActual}"
                      + (cmd.Accion == AccionPublicacion.Publicar && anterior is { } v ? $"; reemplaza_version={v}" : string.Empty);
        var eventosAuditoria = new List<AuditoriaEvento>
        {
            MapeoResultados.Auditar(cmd, auditoria, "publicaciones", p.Id, detalle),
        };
        if (cmd.Accion == AccionPublicacion.Publicar && anterior is { } versionAnterior)
        {
            eventosAuditoria.Add(MapeoResultados.Auditar(
                cmd,
                AccionesAuditoria.PublicacionReemplazada,
                "publicaciones",
                p.Id,
                $"version={versionAnterior}; reemplazada_por={p.VersionActual}"));
        }

        try
        {
            await publicaciones.GuardarConAuditoriasAsync(p, eventosAuditoria, ct);
        }
        catch (ConflictoConcurrenciaException)
        {
            return MapeoResultados.Conflicto<PublicacionDetalleDto>("La ficha fue modificada por otra persona. Recargue e intente de nuevo.", "version_desactualizada");
        }

        return Resultado<PublicacionDetalleDto>.Ok((await publicaciones.ObtenerDetalleAdminAsync(p.Id, ct))!);
    }
}
