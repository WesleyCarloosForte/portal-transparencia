namespace TransparenciaPuertoAdela.Domain.Auditoria;

public static class AccionesAuditoria
{
    public const string LoginOk = "auth.login";
    public const string LoginFallido = "auth.login_fallido";
    public const string LoginBloqueado = "auth.login_bloqueado";
    public const string Logout = "auth.logout";
    public const string MfaConfigurado = "auth.mfa_configurado";
    public const string MfaActivado = "auth.mfa_activado";
    public const string MfaActivacionFallida = "auth.mfa_activacion_fallida";
    public const string UsuarioCreado = "usuarios.creado";
    public const string UsuarioCreacionRechazada = "usuarios.creacion_rechazada";
    public const string SeedSuperadmin = "seed.superadmin_creado";

    public const string ModuloCreado = "modulos.creado";
    public const string ModuloEditado = "modulos.editado";
    public const string ModuloArchivado = "modulos.archivado";
    public const string ContenidoCreado = "contenidos.creado";
    public const string ContenidoEditado = "contenidos.editado";
    public const string ContenidoVisibilidad = "contenidos.visibilidad";
    public const string ArchivoSubido = "archivos.subido";
    public const string ArchivoDescargaAdmin = "archivos.descarga_admin";
    public const string PublicacionCreada = "publicaciones.creada";
    public const string PublicacionEditada = "publicaciones.editada";
    public const string PublicacionNuevaVersion = "publicaciones.nueva_version";
    public const string PublicacionEnviada = "publicaciones.enviada";
    public const string PublicacionAprobada = "publicaciones.aprobada";
    public const string PublicacionRechazada = "publicaciones.rechazada";
    public const string PublicacionPublicada = "publicaciones.publicada";
    public const string PublicacionReemplazada = "publicaciones.reemplazada";

    /// <summary>Unico retiro de una ficha (D9). No hay retiro de emergencia aparte.</summary>
    public const string PublicacionArchivada = "publicaciones.archivada";
}
