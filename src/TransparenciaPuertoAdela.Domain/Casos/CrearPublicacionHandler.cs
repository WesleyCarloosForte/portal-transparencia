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

public sealed class CrearPublicacionHandler(
    IPublicacionRepositorio publicaciones, IModuloRepositorio modulos, IArchivoRepositorio archivos, TimeProvider reloj)
    : RequestHandlerAsync<CrearPublicacionCommand>
{
    public override async Task<CrearPublicacionCommand> HandleAsync(CrearPublicacionCommand cmd, CancellationToken ct = default)
    {
        cmd.Resultado = await EjecutarAsync(cmd, ct);
        return await base.HandleAsync(cmd, ct);
    }

    private async Task<Resultado<PublicacionDetalleDto>> EjecutarAsync(CrearPublicacionCommand cmd, CancellationToken ct)
    {
        var s = cmd.Solicitud;
        var rel = await ResolucionRelaciones.ResolverAsync(s, cmd.ActorId, null, modulos, archivos, ct);
        if (!rel.EsOk)
        {
            return Resultado<PublicacionDetalleDto>.Falla(rel.Estado, rel.Detalle, rel.Errores, rel.Codigo);
        }

        var r = Publicacion.Crear(PublicacionMapeo.Datos(s), rel.Valor!.Modulos, rel.Valor.Adjuntos,
            new ActorPublicacion(cmd.ActorId, cmd.ActorEmail), reloj.GetUtcNow());
        if (!r.EsOk)
        {
            return r.Error!.AResultado<PublicacionDetalleDto>();
        }

        var p = r.Valor!;
        try
        {
            await publicaciones.AgregarAsync(p, MapeoResultados.Auditar(cmd, AccionesAuditoria.PublicacionCreada,
                "publicaciones", p.Id, "version=1"), ct);
        }
        catch (ConflictoConcurrenciaException)
        {
            return MapeoResultados.Conflicto<PublicacionDetalleDto>("No se pudo crear la ficha por un conflicto; reintente.");
        }

        return Resultado<PublicacionDetalleDto>.Ok((await publicaciones.ObtenerDetalleAdminAsync(p.Id, ct))!);
    }
}
