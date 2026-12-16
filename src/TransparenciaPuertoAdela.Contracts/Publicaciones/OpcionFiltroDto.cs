namespace TransparenciaPuertoAdela.Contracts.Publicaciones;

/// <summary>Opcion de un filtro numerico (anio, mes) o de texto (tipo de documento) con su cantidad de documentos.</summary>
public sealed record OpcionFiltroDto<T>(T Valor, int Total);
