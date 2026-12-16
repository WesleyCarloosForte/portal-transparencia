namespace TransparenciaPuertoAdela.Security.Autorizacion;

public static class ClaimsPortal
{
    public const string Permiso = "permiso";
    public const string Nombre = "nombre";

    /// <summary>Presente mientras un rol con MFA obligatorio no haya activado MFA: bloquea todo permiso.</summary>
    public const string MfaPendiente = "mfa_pendiente";

    /// <summary>Sesion iniciada con Seguridad:MfaObligatorio=false; deja de servir si MFA vuelve a ser obligatorio.</summary>
    public const string SesionSinMfa = "sesion_sin_mfa";
}
