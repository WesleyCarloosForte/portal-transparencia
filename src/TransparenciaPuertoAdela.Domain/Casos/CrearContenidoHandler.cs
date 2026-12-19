using Paramore.Brighter;
using TransparenciaPuertoAdela.Contracts.Contenidos;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Domain.Comandos;
using TransparenciaPuertoAdela.Domain.Comunes;
using TransparenciaPuertoAdela.Domain.Contenidos;
using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Domain.Casos;

public sealed class CrearContenidoHandler(IContenidoRepositorio contenidos, TimeProvider reloj) : RequestHandlerAsync<CrearContenidoCommand>
{
    public override async Task<CrearContenidoCommand> HandleAsync(CrearContenidoCommand cmd, CancellationToken ct = default)
    {
        cmd.Resultado = await EjecutarAsync(cmd, ct);
        return await base.HandleAsync(cmd, ct);
    }

    private async Task<Resultado<ContenidoDto>> EjecutarAsync(CrearContenidoCommand cmd, CancellationToken ct)
    {
        var s = cmd.Solicitud;
        var r = ContenidoInstitucional.Crear(s.Clave, s.Grupo, s.Categoria, s.Titulo, s.Texto, s.Enlace,
            s.PendienteConfirmacion, s.Orden, s.Visible, cmd.ActorId, reloj.GetUtcNow());
        if (!r.EsOk)
        {
            return r.Error!.AResultado<ContenidoDto>();
        }

        var c = r.Valor!;
        if (await contenidos.ExisteClaveAsync(c.Clave, ct))
        {
            return MapeoResultados.Conflicto<ContenidoDto>("Ya existe un contenido con esa clave.", "clave_duplicada");
        }

        try
        {
            await contenidos.AgregarAsync(c,
                MapeoResultados.Auditar(cmd, AccionesAuditoria.ContenidoCreado, "contenidos", c.Id, $"clave={c.Clave}"), ct);
        }
        catch (ConflictoConcurrenciaException)
        {
            return MapeoResultados.Conflicto<ContenidoDto>("Ya existe un contenido con esa clave.", "clave_duplicada");
        }

        return Resultado<ContenidoDto>.Ok(ContenidoMapeo.ADto(c));
    }
}
