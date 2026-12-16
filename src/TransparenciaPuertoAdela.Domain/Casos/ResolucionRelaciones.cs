using TransparenciaPuertoAdela.Contracts.Publicaciones;
using TransparenciaPuertoAdela.Domain.Archivos;
using TransparenciaPuertoAdela.Domain.Modulos;
using TransparenciaPuertoAdela.Domain.Publicaciones;
using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Domain.Casos;

public sealed record RelacionesResueltas(IReadOnlyList<Modulo> Modulos, IReadOnlyList<AdjuntoPublicacion> Adjuntos);

internal static class ResolucionRelaciones
{
    /// <summary>
    /// Carga modulos y archivos de la solicitud. Solo se adjuntan archivos propios (<c>creado_por</c> = actor) o ya
    /// adjuntos a la propia ficha. Un archivo inexistente o ajeno da el mismo error (no revela su existencia).
    /// </summary>
    public static async Task<Resultado<RelacionesResueltas>> ResolverAsync(
        GuardarPublicacionRequest s, Guid actorId, Publicacion? ficha,
        IModuloRepositorio modulos, IArchivoRepositorio archivos, CancellationToken ct)
    {
        var modulosIds = s.ModulosIds ?? [];
        var listaModulos = new List<Modulo>();
        foreach (var id in modulosIds.Distinct())
        {
            var m = await modulos.ObtenerAsync(id, ct);
            if (m is null)
            {
                return MapeoResultados.Invalido<RelacionesResueltas>("modulosIds", "Hay modulos inexistentes.");
            }

            listaModulos.Add(m);
        }

        if (listaModulos.Count != modulosIds.Count)
        {
            return MapeoResultados.Invalido<RelacionesResueltas>("modulosIds", "Hay modulos repetidos.");
        }

        var pedidos = s.Archivos ?? [];
        var ids = pedidos.Select(a => a.ArchivoId).Distinct().ToList();
        if (ids.Count != pedidos.Count)
        {
            return MapeoResultados.Invalido<RelacionesResueltas>("archivos", "Hay archivos repetidos.");
        }

        var encontrados = (await archivos.ObtenerVariosAsync(ids, ct)).ToDictionary(a => a.Id);
        var adjuntos = new List<AdjuntoPublicacion>();
        foreach (var p in pedidos)
        {
            var propio = encontrados.TryGetValue(p.ArchivoId, out var a)
                         && (a.CreadoPor == actorId || ficha?.Archivos.Any(x => x.ArchivoId == p.ArchivoId) == true);
            if (!propio)
            {
                return MapeoResultados.Invalido<RelacionesResueltas>("archivos", "Hay archivos no disponibles.");
            }

            adjuntos.Add(new AdjuntoPublicacion(a!, p.Orden, p.Etiqueta));
        }

        return Resultado<RelacionesResueltas>.Ok(new RelacionesResueltas(listaModulos, adjuntos));
    }
}
