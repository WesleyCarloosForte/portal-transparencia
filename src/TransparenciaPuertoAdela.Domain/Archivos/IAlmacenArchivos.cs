namespace TransparenciaPuertoAdela.Domain.Archivos;

/// <summary>
/// Puerto de almacenamiento de archivos: privado, fuera del webroot, con <c>storage_key</c> aleatoria.
/// Escribe en temporal y confirma con renombrado atomico.
/// </summary>
public interface IAlmacenArchivos
{
    /// <summary>Tope de tamano en bytes (igual al de nginx).</summary>
    long TamanoMaximoBytes { get; }

    /// <summary>Copia el flujo a un temporal calculando sha256 y tamano. Lanza <see cref="ArchivoDemasiadoGrandeException"/> si excede.</summary>
    Task<ArchivoTemporal> RecibirAsync(Stream origen, CancellationToken ct = default);

    /// <summary>Mueve el temporal a su lugar definitivo (renombrado atomico) y devuelve la nueva <c>storage_key</c> aleatoria.</summary>
    string Confirmar(ArchivoTemporal temporal);

    /// <summary>Borra un temporal (no toca archivos confirmados).</summary>
    void Descartar(ArchivoTemporal temporal);

    /// <summary>Borra un archivo confirmado (solo para deshacer una carga cuya fila no se pudo guardar).</summary>
    void Eliminar(string storageKey);

    /// <summary>Abre el original para servirlo byte a byte; nulo si no existe.</summary>
    Stream? Abrir(string storageKey);
}
