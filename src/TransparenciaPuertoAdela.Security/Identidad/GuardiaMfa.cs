namespace TransparenciaPuertoAdela.Security.Identidad;

/// <summary>
/// Seguridad:MfaObligatorio=false solo se acepta en un entorno local declarado (Development o Local).
/// En cualquier otro entorno (incluido el nombre vacio) la API se niega a arrancar.
/// </summary>
public static class GuardiaMfa
{
    private static readonly string[] EntornosLocales = ["Development", "Local"];

    public static bool EsEntornoLocal(string? nombreEntorno) =>
        EntornosLocales.Contains(nombreEntorno, StringComparer.OrdinalIgnoreCase);

    public static void Validar(bool mfaObligatorio, string? nombreEntorno)
    {
        if (!mfaObligatorio && !EsEntornoLocal(nombreEntorno))
        {
            throw new InvalidOperationException(
                $"Seguridad:MfaObligatorio=false solo se permite en un entorno local (Development o Local); " +
                $"el entorno actual es '{nombreEntorno}'. Active MFA o ejecute en un entorno local.");
        }
    }
}
