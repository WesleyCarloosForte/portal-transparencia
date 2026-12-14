namespace TransparenciaPuertoAdela.Contracts.Common;

/// <summary>Resultado paginado comun de la API (pagina base 1).</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Pagina, int Tamano);
