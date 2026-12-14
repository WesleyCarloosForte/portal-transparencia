using TransparenciaPuertoAdela.Contracts.Seguridad;

namespace TransparenciaPuertoAdela.Security.Autorizacion;

/// <summary>
/// Mapa estatico rol -> permisos (fuente unica de RBAC). La API valida permisos, nunca roles sueltos.
/// El visitante es anonimo y no tiene permisos.
/// </summary>
public static class MapaPermisos
{
    private static readonly IReadOnlyDictionary<string, IReadOnlySet<string>> PorRol =
        new Dictionary<string, IReadOnlySet<string>>(StringComparer.Ordinal)
        {
            [Roles.SuperadministradorTecnico] = new HashSet<string>(Permisos.Todos),
            [Roles.AdministradorInstitucional] = new HashSet<string>
            {
                Permisos.ModulesRead, Permisos.ModulesWrite,
                Permisos.PublicationsRead, Permisos.PublicationsWrite, Permisos.PublicationsApprove,
                Permisos.ImportsRead, Permisos.ImportsWrite, Permisos.ImportsApprove,
                Permisos.AuditView, Permisos.UsersManage,
            },
            [Roles.EditorPublicador] = new HashSet<string>
            {
                Permisos.ModulesRead, Permisos.ModulesWrite,
                Permisos.PublicationsRead, Permisos.PublicationsWrite,
                Permisos.ImportsRead, Permisos.ImportsWrite,
            },
            [Roles.ResponsableArea] = new HashSet<string>
            {
                Permisos.ModulesRead,
                Permisos.PublicationsRead, Permisos.PublicationsWrite,
            },
            [Roles.AuditorUta] = new HashSet<string>
            {
                Permisos.ModulesRead, Permisos.PublicationsRead, Permisos.ImportsRead,
                Permisos.AuditView,
            },
        };

    private static readonly IReadOnlySet<string> RolesConMfaObligatorio = new HashSet<string>(StringComparer.Ordinal)
    {
        Roles.SuperadministradorTecnico,
        Roles.AdministradorInstitucional,
    };

    public static IReadOnlySet<string> PermisosDe(string rol) =>
        PorRol.TryGetValue(rol, out var permisos) ? permisos : new HashSet<string>();

    public static IReadOnlyList<string> PermisosDe(IEnumerable<string> roles) =>
        roles.SelectMany(PermisosDe).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();

    public static bool RolRequiereMfa(string rol) => RolesConMfaObligatorio.Contains(rol);

    public static bool RequiereMfa(IEnumerable<string> roles) => roles.Any(RolRequiereMfa);
}
