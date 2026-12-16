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
}
