using TransparenciaPuertoAdela.Contracts.Modulos;
using TransparenciaPuertoAdela.Domain.Modulos;

namespace TransparenciaPuertoAdela.Domain.Casos;

public static class ModuloMapeo
{
    public static ModuloDto ADto(Modulo m) =>
        new(m.Id, m.ParentId, m.Slug, m.Nombre, m.Descripcion, m.Orden, m.Visible, m.Activo, m.TokenConcurrencia);

    public static ModuloPublicoDto ADtoPublico(Modulo m, Guid? parentIdPublico, int totalPublicaciones) =>
        new(m.Id, parentIdPublico, m.Slug, m.Nombre, m.Descripcion, m.Orden, totalPublicaciones);

    /// <summary>Lista plana publica: padre = ancestro publico mas cercano; totales por slug (0 si no hay).</summary>
    public static List<ModuloPublicoDto> ADtosPublicos(
        IReadOnlyList<Modulo> publicos, IReadOnlyDictionary<Guid, Guid?> padres, IReadOnlyDictionary<string, int> totales)
    {
        var ids = publicos.Select(m => m.Id).ToHashSet();
        return publicos.Select(m => ADtoPublico(
            m, JerarquiaPublicaModulos.PadrePublico(m.Id, padres, ids), totales.GetValueOrDefault(m.Slug))).ToList();
    }
}
