namespace TransparenciaPuertoAdela.Contracts.Publicaciones;

/// <summary>Opciones de filtro del listado publico; cada lista cuenta aplicando los demas filtros pero no el propio.</summary>
public sealed record FiltrosPublicosDto(
    IReadOnlyList<OpcionFiltroDto<int>> Anios,
    IReadOnlyList<OpcionFiltroDto<int>> Meses,
    IReadOnlyList<OpcionFiltroDto<string>> Tipos,
    IReadOnlyList<SeccionFiltroDto> Secciones);
