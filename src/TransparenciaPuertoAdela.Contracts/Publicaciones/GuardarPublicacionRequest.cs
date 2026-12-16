namespace TransparenciaPuertoAdela.Contracts.Publicaciones;

/// <summary>
/// POST (crear) y PUT (editar). <c>VersionEsperada</c> es obligatorio en PUT (token de la ficha) y se ignora en POST.
/// <c>TipoPeriodo</c>: mensual | trimestral | cuatrimestral | semestral | anual | eventual (o nulo).
/// </summary>
public sealed record GuardarPublicacionRequest(
    string Titulo,
    string? Resumen,
    string? Referencia,
    string? Procedencia,
    string? TipoDocumento,
    string? Dependencia,
    DateOnly? FechaDocumento,
    string? TipoPeriodo,
    int? AnioPeriodo,
    int? NumeroPeriodo,
    IReadOnlyList<Guid> ModulosIds,
    IReadOnlyList<ArchivoAdjuntoRequest> Archivos,
    int? VersionEsperada);
