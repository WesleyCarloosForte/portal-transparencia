using TransparenciaPuertoAdela.Domain.Comunes;

namespace TransparenciaPuertoAdela.Domain.Archivos;

/// <summary>
/// Una fila por carga, con dueno (<see cref="CreadoPor"/>). Si el sha256 ya existe se reutiliza <see cref="StorageKey"/>
/// (una sola copia en disco). El archivo NO tiene visibilidad propia: es publico solo si esta en el snapshot de la
/// version publicada de una publicacion activa.
/// </summary>
public sealed class Archivo
{
    public Guid Id { get; private set; }
    public string Sha256 { get; private set; } = string.Empty;
    public string StorageKey { get; private set; } = string.Empty;
    public string NombreOriginal { get; private set; } = string.Empty;
    public string MimeType { get; private set; } = string.Empty;
    public string TipoValidado { get; private set; } = string.Empty;
    public long TamanoBytes { get; private set; }
    public string? Codificacion { get; private set; }
    public string ScanStatus { get; private set; } = EstadosEscaneo.NoEscaneado;
    public DateTimeOffset CreadoEnUtc { get; private set; }
    public Guid CreadoPor { get; private set; }

    private Archivo()
    {
    }

    public static ResultadoDominio<Archivo> Crear(
        string sha256, string storageKey, string nombreOriginal, string mimeType, string tipoValidado,
        long tamanoBytes, string? codificacion, Guid creadoPor, DateTimeOffset ahora, Guid? id = null)
    {
        var errores = new Dictionary<string, string[]>();
        if (sha256.Length != 64 || !sha256.All(c => c is (>= '0' and <= '9') or (>= 'a' and <= 'f')))
        {
            errores["sha256"] = ["Debe ser 64 caracteres hexadecimales en minuscula."];
        }

        if (string.IsNullOrWhiteSpace(storageKey))
        {
            errores["storageKey"] = ["Obligatoria."];
        }

        if (string.IsNullOrWhiteSpace(nombreOriginal))
        {
            errores["nombreOriginal"] = ["Obligatorio."];
        }

        if (!TiposArchivo.Todos.Contains(tipoValidado))
        {
            errores["tipoValidado"] = ["Tipo no admitido."];
        }

        if (tamanoBytes < 0)
        {
            errores["tamanoBytes"] = ["No puede ser negativo."];
        }

        if (codificacion is not null && !Codificaciones.Todas.Contains(codificacion))
        {
            errores["codificacion"] = ["Codificacion no admitida."];
        }

        if (errores.Count > 0)
        {
            return ResultadoDominio<Archivo>.Falla(CodigoError.Validacion, "Archivo invalido.", errores);
        }

        return ResultadoDominio<Archivo>.Ok(new Archivo
        {
            Id = id ?? Guid.NewGuid(),
            Sha256 = sha256,
            StorageKey = storageKey,
            NombreOriginal = nombreOriginal.Trim(),
            MimeType = mimeType,
            TipoValidado = tipoValidado,
            TamanoBytes = tamanoBytes,
            Codificacion = codificacion,
            ScanStatus = EstadosEscaneo.NoEscaneado,
            CreadoEnUtc = ahora,
            CreadoPor = creadoPor,
        });
    }
}
