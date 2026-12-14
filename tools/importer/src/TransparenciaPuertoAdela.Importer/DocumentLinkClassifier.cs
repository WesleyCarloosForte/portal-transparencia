namespace TransparenciaPuertoAdela.Importer;

public static class DocumentLinkClassifier
{
    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".xlsm", ".csv", ".ods", ".odt", ".ppt", ".pptx", ".zip", ".rar", ".7z", ".txt", ".rtf"
    };

    public static bool IsDocument(Uri uri) => Extensions.Contains(Path.GetExtension(uri.AbsolutePath));
}
