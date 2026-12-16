using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using TransparenciaPuertoAdela.Domain.Archivos;

namespace TransparenciaPuertoAdela.Api.Almacenamiento;

/// <summary>
/// Disco local privado: <c>tmp/</c> para recibir y <c>ab/abcdef...</c> (storage_key aleatoria de 32 hex) para lo confirmado.
/// El renombrado temporal -> definitivo es atomico (mismo volumen). Nunca se sirve como estatico.
/// </summary>
public sealed class AlmacenArchivosLocal : IAlmacenArchivos
{
    private readonly string _raiz;
    private readonly string _tmp;

    public AlmacenArchivosLocal(IOptions<OpcionesAlmacenamiento> opciones)
    {
        TamanoMaximoBytes = opciones.Value.TamanoMaximoBytes;
        _raiz = Path.GetFullPath(opciones.Value.RutaRaiz);
        _tmp = Path.Combine(_raiz, "tmp");
        Directory.CreateDirectory(_tmp);
    }

    public long TamanoMaximoBytes { get; }

    public async Task<ArchivoTemporal> RecibirAsync(Stream origen, CancellationToken ct = default)
    {
        var ruta = Path.Combine(_tmp, Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16)) + ".part");
        long total = 0;
        try
        {
            using var sha = SHA256.Create();
            await using (var destino = new FileStream(ruta, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
            {
                var buffer = new byte[81920];
                int n;
                while ((n = await origen.ReadAsync(buffer, ct)) > 0)
                {
                    total += n;
                    if (total > TamanoMaximoBytes)
                    {
                        throw new ArchivoDemasiadoGrandeException(TamanoMaximoBytes);
                    }

                    sha.TransformBlock(buffer, 0, n, null, 0);
                    await destino.WriteAsync(buffer.AsMemory(0, n), ct);
                }

                sha.TransformFinalBlock([], 0, 0);
                await destino.FlushAsync(ct);
            }

            return new ArchivoTemporal(ruta, Convert.ToHexStringLower(sha.Hash!), total);
        }
        catch
        {
            TryBorrar(ruta);
            throw;
        }
    }

    public string Confirmar(ArchivoTemporal temporal)
    {
        var clave = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(16));
        var destino = RutaDe(clave);
        Directory.CreateDirectory(Path.GetDirectoryName(destino)!);
        File.Move(temporal.Ruta, destino, overwrite: false);
        return clave;
    }

    public void Descartar(ArchivoTemporal temporal)
    {
        // Solo temporales: nunca una ruta fuera de tmp/.
        if (Path.GetFullPath(temporal.Ruta).StartsWith(_tmp + Path.DirectorySeparatorChar, StringComparison.Ordinal))
        {
            TryBorrar(temporal.Ruta);
        }
    }

    public void Eliminar(string storageKey) => TryBorrar(RutaDe(storageKey));

    public Stream? Abrir(string storageKey)
    {
        var ruta = RutaDe(storageKey);
        return File.Exists(ruta)
            ? new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true)
            : null;
    }

    private string RutaDe(string storageKey)
    {
        // storage_key son 32 hex generados por el servidor; se valida igual para impedir recorrido de rutas.
        if (storageKey.Length != 32 || !storageKey.All(c => c is (>= '0' and <= '9') or (>= 'a' and <= 'f')))
        {
            throw new ArgumentException("storage_key invalida.", nameof(storageKey));
        }

        return Path.Combine(_raiz, storageKey[..2], storageKey);
    }

    private static void TryBorrar(string ruta)
    {
        try
        {
            File.Delete(ruta);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
