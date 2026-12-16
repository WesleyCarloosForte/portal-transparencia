using TransparenciaPuertoAdela.Contracts.Archivos;
using TransparenciaPuertoAdela.Domain.Archivos;

namespace TransparenciaPuertoAdela.Domain.Casos;

public static class ArchivoMapeo
{
    public static ArchivoDto ADto(Archivo a) => new(a.Id, a.Sha256, a.NombreOriginal, a.MimeType, a.TipoValidado,
        a.TamanoBytes, a.Codificacion, a.ScanStatus, a.CreadoEnUtc);
}
