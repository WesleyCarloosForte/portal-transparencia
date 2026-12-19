using Paramore.Brighter;
using TransparenciaPuertoAdela.Contracts.Contenidos;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Domain.Comandos;
using TransparenciaPuertoAdela.Domain.Comunes;
using TransparenciaPuertoAdela.Domain.Contenidos;
using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Domain.Casos;

public sealed class CambiarVisibilidadContenidoHandler(IContenidoRepositorio contenidos, TimeProvider reloj) : RequestHandlerAsync<CambiarVisibilidadContenidoCommand>
{
    public override async Task<CambiarVisibilidadContenidoCommand> HandleAsync(CambiarVisibilidadContenidoCommand cmd, CancellationToken ct = default)
    {
        cmd.Resultado = await EjecutarAsync(cmd, ct);
        return await base.HandleAsync(cmd, ct);
    }

    private async Task<Resultado<ContenidoDto>> EjecutarAsync(CambiarVisibilidadContenidoCommand cmd, CancellationToken ct)
    {
        var c = await contenidos.ObtenerAsync(cmd.ContenidoId, ct);
        if (c is null)
        {
            return MapeoResultados.NoEncontrado<ContenidoDto>("Contenido no encontrado.");
        }

        var s = cmd.Solicitud;
        var r = c.CambiarVisibilidad(s.Visible, s.VersionEsperada, cmd.ActorId, reloj.GetUtcNow());
        if (!r.EsOk)
        {
            return r.Error!.AResultado<ContenidoDto>();
        }

        try
        {
            await contenidos.GuardarAsync(c,
                MapeoResultados.Auditar(cmd, AccionesAuditoria.ContenidoVisibilidad, "contenidos", c.Id,
                    $"clave={c.Clave};visible={(c.Visible ? "true" : "false")}"), ct);
        }
        catch (ConflictoConcurrenciaException)
        {
            return MapeoResultados.Conflicto<ContenidoDto>("El contenido fue modificado por otra persona. Recargue e intente de nuevo.");
        }

        return Resultado<ContenidoDto>.Ok(ContenidoMapeo.ADto(c));
    }
}
