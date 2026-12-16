using TransparenciaPuertoAdela.Contracts.Contenidos;
using TransparenciaPuertoAdela.Domain.Contenidos;

namespace TransparenciaPuertoAdela.Domain.Casos;

public static class ContenidoMapeo
{
    public static ContenidoDto ADto(ContenidoInstitucional c) =>
        new(c.Id, c.Clave, c.Grupo, c.Categoria, c.Titulo, c.Texto, c.Enlace, c.PendienteConfirmacion, c.Orden, c.Visible,
            c.TokenConcurrencia, c.EditadoEnUtc, c.EditadoPor);

    public static ContenidoPublicoDto ADtoPublico(ContenidoInstitucional c) =>
        new(c.Clave, c.Grupo, c.Categoria, c.Titulo, c.Texto, c.Enlace, c.PendienteConfirmacion, c.Orden);
}
