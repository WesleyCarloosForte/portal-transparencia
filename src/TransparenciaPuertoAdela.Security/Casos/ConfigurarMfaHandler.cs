using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Paramore.Brighter;
using TransparenciaPuertoAdela.Contracts.Auth;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Domain.Comandos;
using TransparenciaPuertoAdela.Domain.Resultados;
using TransparenciaPuertoAdela.Persistence.Identidad;
using TransparenciaPuertoAdela.Security.Identidad;

namespace TransparenciaPuertoAdela.Security.Casos;

public sealed class ConfigurarMfaHandler(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IAuditoriaRepositorio auditoria,
    IOptions<OpcionesMfa> opciones) : RequestHandlerAsync<ConfigurarMfaCommand>
{
    public override async Task<ConfigurarMfaCommand> HandleAsync(ConfigurarMfaCommand cmd, CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(cmd.ActorId.ToString());
        if (user is null || !user.Activo)
        {
            cmd.Resultado = Resultado<MfaConfigurarResponse>.Falla(EstadoResultado.NoAutenticado);
            return await base.HandleAsync(cmd, ct);
        }

        if (user.TwoFactorEnabled)
        {
            cmd.Resultado = Resultado<MfaConfigurarResponse>.Falla(EstadoResultado.Conflicto, "MFA ya esta activo.");
            return await base.HandleAsync(cmd, ct);
        }

        var clave = await userManager.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrEmpty(clave))
        {
            await userManager.ResetAuthenticatorKeyAsync(user);
            clave = await userManager.GetAuthenticatorKeyAsync(user);
            // El reinicio cambia el sello de seguridad: se reemite la cookie para no cerrar la sesion.
            await signInManager.RefreshSignInAsync(user);
        }

        var emisor = Uri.EscapeDataString(opciones.Value.Emisor);
        var cuenta = Uri.EscapeDataString(user.Email!);
        var uri = $"otpauth://totp/{emisor}:{cuenta}?secret={clave}&issuer={emisor}&digits=6";

        await auditoria.RegistrarAsync(new AuditoriaEvento
        {
            ActorId = user.Id,
            ActorEmail = user.Email,
            Accion = AccionesAuditoria.MfaConfigurado,
            Resultado = ResultadoAuditoria.Ok,
            Entidad = "usuarios",
            EntidadId = user.Id.ToString(),
            Ip = cmd.Contexto.Ip,
            UserAgent = cmd.Contexto.UserAgent,
        }, ct);

        cmd.Resultado = Resultado<MfaConfigurarResponse>.Ok(new MfaConfigurarResponse(clave!, uri));
        return await base.HandleAsync(cmd, ct);
    }
}
