using Microsoft.AspNetCore.Authorization;

namespace TransparenciaPuertoAdela.Security.Autorizacion;

public sealed class PermisoAuthorizationHandler : AuthorizationHandler<PermisoRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PermisoRequirement requirement)
    {
        var usuario = context.User;
        if (usuario.Identity?.IsAuthenticated == true
            && !usuario.HasClaim(c => c.Type == ClaimsPortal.MfaPendiente)
            && usuario.HasClaim(ClaimsPortal.Permiso, requirement.Permiso))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
