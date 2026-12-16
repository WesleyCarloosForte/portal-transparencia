namespace TransparenciaPuertoAdela.Domain.Comunes;

/// <summary>Errores tipados de las reglas de dominio. Los casos de uso los traducen a 400/404/409.</summary>
public enum CodigoError
{
    /// <summary>Datos invalidos (400).</summary>
    Validacion,

    /// <summary>La version/token esperado no coincide con el actual (409).</summary>
    VersionDesactualizada,

    /// <summary>La transicion no existe desde el estado actual (409).</summary>
    TransicionInvalida,

    /// <summary>El estado es terminal (archivada) (409).</summary>
    EstadoTerminal,

    /// <summary>Hay trabajo abierto: no se puede crear una nueva version (409).</summary>
    TrabajoAbierto,

    /// <summary>La relacion padre-hijo de modulos formaria un ciclo (409).</summary>
    CicloModulos,

    /// <summary>El CSV no es UTF-8 (o se declaro Windows-1252) y falta confirmar la codificacion (400).</summary>
    CodificacionNoConfirmada,

    /// <summary>El archivo no pasa la validacion por contenido (400).</summary>
    ArchivoInvalido,

    /// <summary>La entidad ya esta archivada o dada de baja (409).</summary>
    YaArchivado,
}
