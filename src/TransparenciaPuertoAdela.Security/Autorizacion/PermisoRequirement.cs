using Microsoft.AspNetCore.Authorization;

namespace TransparenciaPuertoAdela.Security.Autorizacion;

public sealed class PermisoRequirement(string permiso) : IAuthorizationRequirement
{
    public string Permiso { get; } = permiso;
}
