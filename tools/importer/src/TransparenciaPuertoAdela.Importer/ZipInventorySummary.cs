namespace TransparenciaPuertoAdela.Importer;

public sealed record ZipInventorySummary(
    int FilasInventario,
    int EntradasZip,
    int ArchivosHasheados,
    int HashCoincide,
    int HashDiscrepante,
    int HashDeclaradoVacio,
    int ArchivosFaltantesEnZip,
    int EntradasZipFueraDeInventario,
    int TamanoDiscrepante,
    int Sha256UnicosCalculados,
    int GruposDuplicados,
    int FilasEnGruposDuplicados,
    int SinTitulo,
    int SinAnio,
    long BytesTotalesCalculados,
    int NeedsReview = 0,
    int TituloRecuperado = 0,
    int FechaPublicacionPagina = 0,
    int PeriodoDocumento = 0,
    int Omitidos = 0);
