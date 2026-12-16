using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using TransparenciaPuertoAdela.Persistence.Identidad;
using TransparenciaPuertoAdela.Security.Autorizacion;

namespace TransparenciaPuertoAdela.Security.Identidad;

/// <summary>Agrega permisos como claims y la marca mfa_pendiente al principal de la cookie.</summary>
public sealed class PortalClaimsPrincipalFactory(
    UserManager<ApplicationUser> userManager,
    RoleManager<ApplicationRole> roleManager,
    IOptions<IdentityOptions> options,
    IOptions<OpcionesSeguridad> seguridad)
    : UserClaimsPrincipalFactory<ApplicationUser, ApplicationRole>(userManager, roleManager, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var identidad = await base.GenerateClaimsAsync(user);
        var roles = await UserManager.GetRolesAsync(user);

        identidad.AddClaim(new Claim(ClaimsPortal.Nombre, user.Nombre));
        foreach (var permiso in MapaPermisos.PermisosDe(roles))
        {
            identidad.AddClaim(new Claim(ClaimsPortal.Permiso, permiso));
        }

        if (!seguridad.Value.MfaObligatorio)
        {
            identidad.AddClaim(new Claim(ClaimsPortal.SesionSinMfa, "true"));
        }
        else if (MapaPermisos.RequiereMfa(roles) && !user.TwoFactorEnabled)
        {
            identidad.AddClaim(new Claim(ClaimsPortal.MfaPendiente, "true"));
        }

        return identidad;
    }
}
