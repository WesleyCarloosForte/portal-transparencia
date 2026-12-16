using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using TransparenciaPuertoAdela.Security.Identidad;

namespace TransparenciaPuertoAdela.Security.Autorizacion;

public sealed class PermisoAuthorizationHandler(IOptions<OpcionesSeguridad> seguridad) : AuthorizationHandler<PermisoRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PermisoRequirement requirement)
    {
        var usuario = context.User;
        if (usuario.Identity?.IsAuthenticated == true
            && !usuario.HasClaim(c => c.Type == ClaimsPortal.MfaPendiente)
            && !(seguridad.Value.MfaObligatorio && usuario.HasClaim(c => c.Type == ClaimsPortal.SesionSinMfa))
            && usuario.HasClaim(ClaimsPortal.Permiso, requirement.Permiso))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
