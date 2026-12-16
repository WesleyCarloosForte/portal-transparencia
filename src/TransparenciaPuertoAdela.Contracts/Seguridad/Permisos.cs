namespace TransparenciaPuertoAdela.Contracts.Seguridad;

/// <summary>Permisos del portal (se emiten como claims y se validan con politicas en la API).</summary>
public static class Permisos
{
    public const string ModulesRead = "modules.read";
    public const string ModulesWrite = "modules.write";
    public const string ContenidosRead = "contenidos.leer";
    public const string ContenidosWrite = "contenidos.escribir";
    public const string PublicationsRead = "publications.read";
    public const string PublicationsWrite = "publications.write";
    public const string PublicationsApprove = "publications.approve";
    public const string PublicationsPublish = "publications.publish";
    public const string PublicationsRetire = "publications.retire";
    public const string ImportsRead = "imports.read";
    public const string ImportsWrite = "imports.write";
    public const string ImportsApprove = "imports.approve";
    public const string AuditView = "audit.view";
    public const string UsersManage = "users.manage";

    public static readonly IReadOnlyList<string> Todos =
    [
        ModulesRead, ModulesWrite,
        ContenidosRead, ContenidosWrite,
        PublicationsRead, PublicationsWrite, PublicationsApprove, PublicationsPublish, PublicationsRetire,
        ImportsRead, ImportsWrite, ImportsApprove,
        AuditView, UsersManage,
    ];
}
