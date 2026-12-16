using Paramore.Brighter;
using TransparenciaPuertoAdela.Contracts.Archivos;
using TransparenciaPuertoAdela.Domain.Archivos;
using TransparenciaPuertoAdela.Domain.Archivos.Validacion;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Domain.Comandos;
using TransparenciaPuertoAdela.Domain.Resultados;

namespace TransparenciaPuertoAdela.Domain.Casos;

/// <summary>
/// Recibe a temporal (sha256 + tope), valida por contenido, reutiliza la copia en disco si el sha256 ya existe
/// (una fila por carga, con dueno) y confirma con renombrado atomico. El original no se altera.
/// </summary>
public sealed class SubirArchivoHandler(IArchivoRepositorio archivos, IAlmacenArchivos almacen, TimeProvider reloj)
    : RequestHandlerAsync<SubirArchivoCommand>
{
    public override async Task<SubirArchivoCommand> HandleAsync(SubirArchivoCommand cmd, CancellationToken ct = default)
    {
        cmd.Resultado = await EjecutarAsync(cmd, ct);
        return await base.HandleAsync(cmd, ct);
    }

    private async Task<Resultado<ArchivoDto>> EjecutarAsync(SubirArchivoCommand cmd, CancellationToken ct)
    {
        ArchivoTemporal temporal;
        try
        {
            temporal = await almacen.RecibirAsync(cmd.Contenido, ct);
        }
        catch (ArchivoDemasiadoGrandeException ex)
        {
            return Resultado<ArchivoDto>.Falla(EstadoResultado.DemasiadoGrande, ex.Message, codigo: "archivo_demasiado_grande");
        }

        string? claveNueva = null;
        try
        {
            if (temporal.TamanoBytes == 0)
            {
                return MapeoResultados.Invalido<ArchivoDto>("archivo", "El archivo esta vacio.", "archivo_invalido");
            }

            var v = ValidadorArchivos.Validar(temporal, cmd.NombreOriginal, cmd.Codificacion, cmd.ConfirmarCodificacion, cmd.Separador);
            if (!v.EsOk)
            {
                return v.Error!.AResultado<ArchivoDto>();
            }

            var clave = await archivos.BuscarStorageKeyPorSha256Async(temporal.Sha256, ct);
            if (clave is not null && almacen.Abrir(clave) is { } existente)
            {
                existente.Dispose();
                almacen.Descartar(temporal);
            }
            else
            {
                clave = claveNueva = almacen.Confirmar(temporal);
            }

            var creado = Archivo.Crear(temporal.Sha256, clave, NombreSeguro(cmd.NombreOriginal), v.Valor!.MimeType,
                v.Valor.TipoValidado, temporal.TamanoBytes, v.Valor.Codificacion, cmd.ActorId, reloj.GetUtcNow());
            if (!creado.EsOk)
            {
                return creado.Error!.AResultado<ArchivoDto>();
            }

            var a = creado.Valor!;
            await archivos.AgregarAsync(a, MapeoResultados.Auditar(cmd, AccionesAuditoria.ArchivoSubido, "archivos", a.Id,
                $"tipo={a.TipoValidado}; bytes={a.TamanoBytes}"), ct);
            claveNueva = null;
            return Resultado<ArchivoDto>.Ok(ArchivoMapeo.ADto(a));
        }
        finally
        {
            almacen.Descartar(temporal);
            if (claveNueva is not null)
            {
                almacen.Eliminar(claveNueva); // no se pudo guardar la fila: no dejar huerfano
            }
        }
    }

    private static string NombreSeguro(string nombre)
    {
        var soloNombre = Path.GetFileName(nombre.Replace('\\', '/'));
        var limpio = new string(soloNombre.Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (limpio.Length > 255)
        {
            limpio = limpio[^255..];
        }

        return limpio.Length == 0 ? "archivo" : limpio;
    }
}
