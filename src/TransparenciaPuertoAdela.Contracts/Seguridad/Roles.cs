namespace TransparenciaPuertoAdela.Contracts.Seguridad;

/// <summary>Roles del portal. El visitante es anonimo (sin rol).</summary>
public static class Roles
{
    public const string SuperadministradorTecnico = "superadministrador_tecnico";
    public const string AdministradorInstitucional = "administrador_institucional";
    public const string EditorPublicador = "editor_publicador";
    public const string ResponsableArea = "responsable_area";
    public const string AuditorUta = "auditor_uta";

    public static readonly IReadOnlyList<string> Todos =
    [
        SuperadministradorTecnico,
        AdministradorInstitucional,
        EditorPublicador,
        ResponsableArea,
        AuditorUta,
    ];
}
