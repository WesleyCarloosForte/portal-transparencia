using Microsoft.AspNetCore.Identity;
using Paramore.Brighter;
using TransparenciaPuertoAdela.Domain.Auditoria;
using TransparenciaPuertoAdela.Domain.Comandos;
using TransparenciaPuertoAdela.Domain.Resultados;
using TransparenciaPuertoAdela.Persistence.Identidad;

namespace TransparenciaPuertoAdela.Security.Casos;

public sealed class ActivarMfaHandler(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IAuditoriaRepositorio auditoria) : RequestHandlerAsync<ActivarMfaCommand>
{
    public override async Task<ActivarMfaCommand> HandleAsync(ActivarMfaCommand cmd, CancellationToken ct = default)
    {
        cmd.Resultado = await EjecutarAsync(cmd, ct);
        return await base.HandleAsync(cmd, ct);
    }

    private async Task<Resultado<SinValor>> EjecutarAsync(ActivarMfaCommand cmd, CancellationToken ct)
    {
        var user = await userManager.FindByIdAsync(cmd.ActorId.ToString());
        if (user is null || !user.Activo)
        {
            return Resultado<SinValor>.Falla(EstadoResultado.NoAutenticado);
        }

        if (user.TwoFactorEnabled)
        {
            return Resultado<SinValor>.Falla(EstadoResultado.Invalido, "MFA ya esta activo.");
        }

        var codigo = (cmd.Codigo ?? string.Empty).Replace(" ", string.Empty).Replace("-", string.Empty);
        var clavePresente = !string.IsNullOrEmpty(await userManager.GetAuthenticatorKeyAsync(user));
        var valido = clavePresente && codigo.Length > 0 && await userManager.VerifyTwoFactorTokenAsync(
            user, userManager.Options.Tokens.AuthenticatorTokenProvider, codigo);
        if (!valido)
        {
            await Registrar(cmd, user, AccionesAuditoria.MfaActivacionFallida, ResultadoAuditoria.Fallo, ct);
            return Resultado<SinValor>.Falla(EstadoResultado.Invalido, "Codigo MFA invalido.",
                new Dictionary<string, string[]> { ["codigo"] = ["Codigo invalido."] });
        }

        await userManager.SetTwoFactorEnabledAsync(user, true);
        // Reemite la cookie: cambia el sello y desaparece la marca mfa_pendiente.
        await signInManager.RefreshSignInAsync(user);
        await Registrar(cmd, user, AccionesAuditoria.MfaActivado, ResultadoAuditoria.Ok, ct);
        return Resultado<SinValor>.Ok(SinValor.Instancia);
    }

    private Task Registrar(ActivarMfaCommand cmd, ApplicationUser user, string accion, string resultado, CancellationToken ct) =>
        auditoria.RegistrarAsync(new AuditoriaEvento
        {
            ActorId = user.Id,
            ActorEmail = user.Email,
            Accion = accion,
            Resultado = resultado,
            Entidad = "usuarios",
            EntidadId = user.Id.ToString(),
            Ip = cmd.Contexto.Ip,
            UserAgent = cmd.Contexto.UserAgent,
        }, ct);
}
