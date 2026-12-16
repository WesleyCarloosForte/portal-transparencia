using Paramore.Brighter;
using TransparenciaPuertoAdela.Contracts.Modulos;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Domain.Comandos;
using TransparenciaPuertoAdela.Domain.Comunes;
using TransparenciaPuertoAdela.Domain.Modulos;
using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Domain.Casos;

public sealed class ArchivarModuloHandler(IModuloRepositorio modulos, TimeProvider reloj) : RequestHandlerAsync<ArchivarModuloCommand>
{
    public override async Task<ArchivarModuloCommand> HandleAsync(ArchivarModuloCommand cmd, CancellationToken ct = default)
    {
        cmd.Resultado = await EjecutarAsync(cmd, ct);
        return await base.HandleAsync(cmd, ct);
    }

    private async Task<Resultado<ModuloDto>> EjecutarAsync(ArchivarModuloCommand cmd, CancellationToken ct)
    {
        var m = await modulos.ObtenerAsync(cmd.ModuloId, ct);
        if (m is null)
        {
            return MapeoResultados.NoEncontrado<ModuloDto>("Modulo no encontrado.");
        }

        var r = m.Archivar(cmd.Solicitud.VersionEsperada, cmd.ActorId, reloj.GetUtcNow(), cmd.Solicitud.Motivo);
        if (!r.EsOk)
        {
            return r.Error!.AResultado<ModuloDto>();
        }

        try
        {
            await modulos.GuardarAsync(m,
                MapeoResultados.Auditar(cmd, AccionesAuditoria.ModuloArchivado, "modulos", m.Id, $"slug={m.Slug}"), ct);
        }
        catch (ConflictoConcurrenciaException)
        {
            return MapeoResultados.Conflicto<ModuloDto>("El modulo fue modificado por otra persona. Recargue e intente de nuevo.");
        }

        return Resultado<ModuloDto>.Ok(ModuloMapeo.ADto(m));
    }
}
