namespace TransparenciaPuertoAdela.Domain.Publicaciones;

/// <summary>Criterios de orden del listado publico.</summary>
public static class OrdenPublicaciones
{
    public const string Periodo = "periodo";
    public const string Fecha = "fecha";

    public static bool EsValido(string? orden) => orden is null or Periodo or Fecha;
}
