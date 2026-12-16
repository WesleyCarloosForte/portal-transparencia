namespace TransparenciaPuertoAdela.Security.Identidad;

public sealed class OpcionesSeguridad
{
    public const string Seccion = "Seguridad";

    /// <summary>
    /// true (por defecto): los roles administrativos exigen MFA. false: excepcion solo para entornos locales,
    /// el login termina con usuario y contrasena. No modifica two_factor_enabled ni los secretos.
    /// </summary>
    public bool MfaObligatorio { get; set; } = true;
}
