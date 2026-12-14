namespace TransparenciaPuertoAdela.Importer;

/// <summary>Fila del manifiesto propio del inventario local del zip. NULL = dato no verificable/vacío en origen.</summary>
public sealed record ZipInventoryRow(
    string RutaEnZip,
    string UrlOrigen,
    long? BytesDeclarados,
    long? BytesCalculados,
    string? Sha256Calculado,
    string? Sha256Declarado,
    bool Coincide,
    string? GrupoDuplicado,
    string? Seccion,
    string? AnioPublicacion,
    string? Titulo,
    string? Estado,
    string? TituloProvisorio = null,
    bool NeedsReview = false,
    string? MotivoRevision = null,
    string? FechaSubidaWp = null,
    string? TituloRecuperado = null,
    string? FuenteTitulo = null,
    string? FechaPublicacionPagina = null,
    string? PeriodoDocumento = null);
