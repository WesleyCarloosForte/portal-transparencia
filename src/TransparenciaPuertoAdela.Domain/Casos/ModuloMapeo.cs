using TransparenciaPuertoAdela.Contracts.Modulos;
using TransparenciaPuertoAdela.Domain.Modulos;

namespace TransparenciaPuertoAdela.Domain.Casos;

public static class ModuloMapeo
{
    public static ModuloDto ADto(Modulo m) =>
        new(m.Id, m.ParentId, m.Slug, m.Nombre, m.Descripcion, m.Orden, m.Visible, m.Activo, m.TokenConcurrencia);

    public static ModuloPublicoDto ADtoPublico(Modulo m) =>
        new(m.Id, m.ParentId, m.Slug, m.Nombre, m.Descripcion, m.Orden);
}
