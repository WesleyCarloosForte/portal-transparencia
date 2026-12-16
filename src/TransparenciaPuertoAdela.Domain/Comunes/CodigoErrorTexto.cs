namespace TransparenciaPuertoAdela.Domain.Comunes;

/// <summary>Codigos estables (snake_case) que la API devuelve en <c>extensions.codigo</c> del ProblemDetails.</summary>
public static class CodigoErrorTexto
{
    public static string Texto(this CodigoError c) => c switch
    {
        CodigoError.Validacion => "validacion",
        CodigoError.VersionDesactualizada => "version_desactualizada",
        CodigoError.TransicionInvalida => "transicion_invalida",
        CodigoError.EstadoTerminal => "estado_terminal",
        CodigoError.TrabajoAbierto => "trabajo_abierto",
        CodigoError.CicloModulos => "ciclo_modulos",
        CodigoError.CodificacionNoConfirmada => "codificacion_no_confirmada",
        CodigoError.ArchivoInvalido => "archivo_invalido",
        CodigoError.YaArchivado => "ya_archivado",
        _ => "error",
    };

    /// <summary>Validacion, archivo invalido y codificacion no confirmada son 400; el resto de reglas, 409.</summary>
    public static bool Es400(this CodigoError c) =>
        c is CodigoError.Validacion or CodigoError.ArchivoInvalido or CodigoError.CodificacionNoConfirmada;
}
