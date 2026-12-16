using Paramore.Brighter;
using TransparenciaPuertoAdela.Contracts.Modulos;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Domain.Comandos;
using TransparenciaPuertoAdela.Domain.Comunes;
using TransparenciaPuertoAdela.Domain.Modulos;
using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Domain.Casos;

public sealed class CrearModuloHandler(IModuloRepositorio modulos, TimeProvider reloj) : RequestHandlerAsync<CrearModuloCommand>
{
    public override async Task<CrearModuloCommand> HandleAsync(CrearModuloCommand cmd, CancellationToken ct = default)
    {
        cmd.Resultado = await EjecutarAsync(cmd, ct);
        return await base.HandleAsync(cmd, ct);
    }

    private async Task<Resultado<ModuloDto>> EjecutarAsync(CrearModuloCommand cmd, CancellationToken ct)
    {
        var s = cmd.Solicitud;
        if (s.ParentId is { } padreId)
        {
            var padre = await modulos.ObtenerAsync(padreId, ct);
            if (padre is null || !padre.Activo)
            {
                return MapeoResultados.Invalido<ModuloDto>("parentId", "El modulo padre no existe o esta archivado.");
            }
        }

        var r = Modulo.Crear(s.ParentId, s.Slug, s.Nombre ?? string.Empty, s.Descripcion, s.Orden, s.Visible,
            cmd.ActorId, reloj.GetUtcNow());
        if (!r.EsOk)
        {
            return r.Error!.AResultado<ModuloDto>();
        }

        var m = r.Valor!;
        if (await modulos.ExisteSlugAsync(m.Slug, null, ct))
        {
            return MapeoResultados.Conflicto<ModuloDto>("Ya existe un modulo con ese slug.", "slug_duplicado");
        }

        try
        {
            await modulos.AgregarAsync(m,
                MapeoResultados.Auditar(cmd, AccionesAuditoria.ModuloCreado, "modulos", m.Id, $"slug={m.Slug}"), ct);
        }
        catch (ConflictoConcurrenciaException)
        {
            return MapeoResultados.Conflicto<ModuloDto>("Ya existe un modulo con ese slug.", "slug_duplicado");
        }

        return Resultado<ModuloDto>.Ok(ModuloMapeo.ADto(m));
    }
}
