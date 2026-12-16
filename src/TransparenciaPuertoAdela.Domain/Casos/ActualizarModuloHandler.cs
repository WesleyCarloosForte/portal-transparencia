using Paramore.Brighter;
using TransparenciaPuertoAdela.Contracts.Modulos;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Domain.Comandos;
using TransparenciaPuertoAdela.Domain.Comunes;
using TransparenciaPuertoAdela.Domain.Modulos;
using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Domain.Casos;

public sealed class ActualizarModuloHandler(IModuloRepositorio modulos) : RequestHandlerAsync<ActualizarModuloCommand>
{
    public override async Task<ActualizarModuloCommand> HandleAsync(ActualizarModuloCommand cmd, CancellationToken ct = default)
    {
        cmd.Resultado = await EjecutarAsync(cmd, ct);
        return await base.HandleAsync(cmd, ct);
    }

    private async Task<Resultado<ModuloDto>> EjecutarAsync(ActualizarModuloCommand cmd, CancellationToken ct)
    {
        var m = await modulos.ObtenerAsync(cmd.ModuloId, ct);
        if (m is null)
        {
            return MapeoResultados.NoEncontrado<ModuloDto>("Modulo no encontrado.");
        }

        var s = cmd.Solicitud;
        var slug = (s.Slug ?? string.Empty).Trim();
        if (slug.Length > 0 && await modulos.ExisteSlugAsync(slug, m.Id, ct))
        {
            return MapeoResultados.Conflicto<ModuloDto>("Ya existe un modulo con ese slug.", "slug_duplicado");
        }

        var padreCiclo = false;
        if (s.ParentId is { } padreId)
        {
            var padre = await modulos.ObtenerAsync(padreId, ct);
            if (padre is null || !padre.Activo)
            {
                return MapeoResultados.Invalido<ModuloDto>("parentId", "El modulo padre no existe o esta archivado.");
            }

            padreCiclo = CiclosModulos.CreariaCiclo(m.Id, padreId, await modulos.ObtenerMapaPadresAsync(ct));
        }

        var r = m.Actualizar(s.ParentId, slug, s.Nombre ?? string.Empty, s.Descripcion, s.Orden, s.Visible,
            s.VersionEsperada, padreCiclo);
        if (!r.EsOk)
        {
            return r.Error!.AResultado<ModuloDto>();
        }

        try
        {
            await modulos.GuardarAsync(m,
                MapeoResultados.Auditar(cmd, AccionesAuditoria.ModuloEditado, "modulos", m.Id, $"slug={m.Slug}"), ct);
        }
        catch (ConflictoConcurrenciaException)
        {
            return MapeoResultados.Conflicto<ModuloDto>("El modulo fue modificado por otra persona. Recargue e intente de nuevo.");
        }

        return Resultado<ModuloDto>.Ok(ModuloMapeo.ADto(m));
    }
}
