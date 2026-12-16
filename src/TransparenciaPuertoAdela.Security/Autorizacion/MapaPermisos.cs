using TransparenciaPuertoAdela.Contracts.Seguridad;

namespace TransparenciaPuertoAdela.Security.Autorizacion;

/// <summary>
/// Mapa estatico rol -> permisos (fuente unica de RBAC). La API valida permisos, nunca roles sueltos.
/// El visitante es anonimo y no tiene permisos.
/// </summary>
public static class MapaPermisos
{
    /// <summary>
    /// Permisos que otorga <c>publications.write</c> ademas de si mismo (decisiones D2, D3, D9:
    /// sin regla de dos personas; un unico punto donde se define). Se aplica a todos los roles.
    /// </summary>
    private static readonly string[] DerivadosDeEscrituraPublicaciones =
    [
        Permisos.PublicationsApprove,
        Permisos.PublicationsPublish,
        Permisos.PublicationsRetire,
    ];

    private static readonly IReadOnlyDictionary<string, IReadOnlySet<string>> PorRol =
        ExpandirDerivados(new Dictionary<string, IReadOnlySet<string>>(StringComparer.Ordinal)
        {
            [Roles.SuperadministradorTecnico] = new HashSet<string>(Permisos.Todos),
            [Roles.AdministradorInstitucional] = new HashSet<string>
            {
                Permisos.ModulesRead, Permisos.ModulesWrite,
                Permisos.ContenidosRead, Permisos.ContenidosWrite,
                Permisos.PublicationsRead, Permisos.PublicationsWrite,
                Permisos.ImportsRead, Permisos.ImportsWrite, Permisos.ImportsApprove,
                Permisos.AuditView, Permisos.UsersManage,
            },
            [Roles.EditorPublicador] = new HashSet<string>
            {
                Permisos.ModulesRead, Permisos.ModulesWrite,
                Permisos.ContenidosRead, Permisos.ContenidosWrite,
                Permisos.PublicationsRead, Permisos.PublicationsWrite,
                Permisos.ImportsRead, Permisos.ImportsWrite,
            },
            [Roles.ResponsableArea] = new HashSet<string>
            {
                Permisos.ModulesRead, Permisos.ContenidosRead,
                Permisos.PublicationsRead, Permisos.PublicationsWrite,
            },
            [Roles.AuditorUta] = new HashSet<string>
            {
                Permisos.ModulesRead, Permisos.ContenidosRead, Permisos.PublicationsRead, Permisos.ImportsRead,
                Permisos.AuditView,
            },
        });

    private static readonly IReadOnlySet<string> RolesConMfaObligatorio = new HashSet<string>(StringComparer.Ordinal)
    {
        Roles.SuperadministradorTecnico,
        Roles.AdministradorInstitucional,
    };

    private static IReadOnlyDictionary<string, IReadOnlySet<string>> ExpandirDerivados(
        Dictionary<string, IReadOnlySet<string>> basePorRol)
    {
        var resultado = new Dictionary<string, IReadOnlySet<string>>(StringComparer.Ordinal);
        foreach (var (rol, permisos) in basePorRol)
        {
            var conjunto = new HashSet<string>(permisos, StringComparer.Ordinal);
            if (conjunto.Contains(Permisos.PublicationsWrite))
            {
                conjunto.UnionWith(DerivadosDeEscrituraPublicaciones);
            }

            resultado[rol] = conjunto;
        }

        return resultado;
    }

    public static IReadOnlySet<string> PermisosDe(string rol) =>
        PorRol.TryGetValue(rol, out var permisos) ? permisos : new HashSet<string>();

    public static IReadOnlyList<string> PermisosDe(IEnumerable<string> roles) =>
        roles.SelectMany(PermisosDe).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();

    public static bool RolRequiereMfa(string rol) => RolesConMfaObligatorio.Contains(rol);

    public static bool RequiereMfa(IEnumerable<string> roles) => roles.Any(RolRequiereMfa);
}
