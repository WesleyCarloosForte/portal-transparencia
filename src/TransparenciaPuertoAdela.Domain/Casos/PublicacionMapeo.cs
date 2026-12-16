using TransparenciaPuertoAdela.Contracts.Publicaciones;
using TransparenciaPuertoAdela.Domain.Publicaciones;

namespace TransparenciaPuertoAdela.Domain.Casos;

public static class PublicacionMapeo
{
    public static DatosPublicacion Datos(GuardarPublicacionRequest s) => new(
        s.Titulo ?? string.Empty, s.Resumen, s.Referencia, s.Procedencia, s.TipoDocumento, s.Dependencia,
        s.FechaDocumento, s.TipoPeriodo, s.AnioPeriodo, s.NumeroPeriodo);
}
