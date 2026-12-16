using Microsoft.AspNetCore.Identity;

namespace TransparenciaPuertoAdela.Security.Casos;

internal static class ExtensionesIdentity
{
    public static IReadOnlyDictionary<string, string[]> AErrores(this IEnumerable<IdentityError> errores, string campo) =>
        new Dictionary<string, string[]> { [campo] = errores.Select(e => e.Description).ToArray() };
}
