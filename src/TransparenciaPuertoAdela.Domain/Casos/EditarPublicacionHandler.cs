using Paramore.Brighter;
using TransparenciaPuertoAdela.Contracts.Publicaciones;
using TransparenciaPuertoAdela.Domain.Archivos;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Domain.Comandos;
using TransparenciaPuertoAdela.Domain.Comunes;
using TransparenciaPuertoAdela.Domain.Modulos;
using TransparenciaPuertoAdela.Domain.Publicaciones;
using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Domain.Casos;

public sealed class EditarPublicacionHandler(
    IPublicacionRepositorio publicaciones, IModuloRepositorio modulos, IArchivoRepositorio archivos, TimeProvider reloj)
    : RequestHandlerAsync<EditarPublicacionCommand>
{
    public override async Task<EditarPublicacionCommand> HandleAsync(EditarPublicacionCommand cmd, CancellationToken ct = default)
    {
        cmd.Resultado = await EjecutarAsync(cmd, ct);
        return await base.HandleAsync(cmd, ct);
    }

    private async Task<Resultado<PublicacionDetalleDto>> EjecutarAsync(EditarPublicacionCommand cmd, CancellationToken ct)
    {
        var p = await publicaciones.ObtenerAsync(cmd.PublicacionId, ct);
        if (p is null || (cmd.SoloPropio && p.CreadoPor != cmd.ActorId))
        {
            return MapeoResultados.NoEncontrado<PublicacionDetalleDto>("Ficha no encontrada.");
        }

        var s = cmd.Solicitud;
        if (s.VersionEsperada is null)
        {
            return MapeoResultados.Invalido<PublicacionDetalleDto>("versionEsperada", "Es obligatoria al editar.");
        }

        var rel = await ResolucionRelaciones.ResolverAsync(s, cmd.ActorId, p, modulos, archivos, ct);
        if (!rel.EsOk)
        {
            return Resultado<PublicacionDetalleDto>.Falla(rel.Estado, rel.Detalle, rel.Errores, rel.Codigo);
        }

        var r = p.Editar(PublicacionMapeo.Datos(s), rel.Valor!.Modulos, rel.Valor.Adjuntos, s.VersionEsperada.Value,
            new ActorPublicacion(cmd.ActorId, cmd.ActorEmail), reloj.GetUtcNow());
        if (!r.EsOk)
        {
            return r.Error!.AResultado<PublicacionDetalleDto>();
        }

        var accion = p.RevisionesPendientes[^1].Evento == EventosRevision.NuevaVersion
            ? AccionesAuditoria.PublicacionNuevaVersion
            : AccionesAuditoria.PublicacionEditada;
        try
        {
            await publicaciones.GuardarAsync(p,
                MapeoResultados.Auditar(cmd, accion, "publicaciones", p.Id, $"version={p.VersionActual}"), ct);
        }
        catch (ConflictoConcurrenciaException)
        {
            return MapeoResultados.Conflicto<PublicacionDetalleDto>("La ficha fue modificada por otra persona. Recargue e intente de nuevo.", "version_desactualizada");
        }

        return Resultado<PublicacionDetalleDto>.Ok((await publicaciones.ObtenerDetalleAdminAsync(p.Id, ct))!);
    }
}
